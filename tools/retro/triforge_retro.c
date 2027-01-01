/* RetroAchievements for Triforge: rcheevos' rc_client (https://github.com/RetroAchievements/rcheevos, MIT) behind a few plain functions, each
 * with types that are the same on every system (rc_client's own structures hold time_t, size_t and unions). Casual mode only, as
 * RetroAchievements asks of the ports of a game: it is set here, and nothing can change it.
 *
 * Everything is called from one thread at a time (built with RC_NO_THREADS): Triforge.Engine/Retro/RetroClient.cs. */
#include <stdint.h>
#include <string.h>
#include "rc_client.h"
#include "rc_version.h"

#if defined(_WIN32)
  #define TF __declspec(dllexport)
#else
  #define TF __attribute__((visibility("default")))
#endif

typedef struct tf_achievement {
  int64_t unlock_time;
  const char* title;
  const char* description;
  const char* badge_url;
  const char* badge_locked_url;
  const char* progress;
  const char* label;          /* its group in a list */
  uint32_t id, points;
  int32_t unlocked, category, type, bucket;
  float percent, rarity;
} tf_achievement;

typedef struct tf_event {
  const char* text;            /* a server's error, a set's name */
  const char* api;
  tf_achievement achievement;
  uint32_t type, has_achievement;
  int32_t result;
} tf_event;

typedef struct tf_game {
  const char* title;
  const char* badge_url;
  const char* hash;
  uint32_t id, total, unlocked, unsupported, points, points_unlocked;
} tf_game;

typedef uint32_t (*tf_read)(uint32_t address, uint8_t* buffer, uint32_t count);
typedef void (*tf_call)(const char* url, const char* post, const char* type, void* answer, void* data);
typedef void (*tf_told)(const tf_event* event);
typedef void (*tf_log)(const char* message);
typedef void (*tf_done)(int32_t result, const char* error);
typedef void (*tf_visit)(const tf_achievement* achievement);

static struct { tf_read read; tf_call call; tf_told told; tf_log log; } s;

static uint32_t read_memory(uint32_t address, uint8_t* buffer, uint32_t count, rc_client_t* client) {
  (void)client;
  return s.read(address, buffer, count);
}

static void server_call(const rc_api_request_t* request, rc_client_server_callback_t callback, void* data, rc_client_t* client) {
  (void)client;
  s.call(request->url, request->post_data, request->content_type, (void*)callback, data);
}

static void log_message(const char* message, const rc_client_t* client) {
  (void)client;
  s.log(message);
}

static void fill(tf_achievement* to, const rc_client_achievement_t* a, const char* label) {
  memset(to, 0, sizeof(*to));
  to->unlock_time = (int64_t)a->unlock_time;
  to->title = a->title;
  to->description = a->description;
  to->badge_url = a->badge_url;
  to->badge_locked_url = a->badge_locked_url;
  to->progress = a->measured_progress;
  to->label = label;
  to->id = a->id;
  to->points = a->points;
  to->unlocked = (a->unlocked & RC_CLIENT_ACHIEVEMENT_UNLOCKED_SOFTCORE) != 0 || a->state == RC_CLIENT_ACHIEVEMENT_STATE_UNLOCKED;
  to->category = a->category;
  to->type = a->type;
  to->bucket = a->bucket;
  to->percent = a->measured_percent;
  to->rarity = a->rarity;
}

static void event_handler(const rc_client_event_t* event, rc_client_t* client) {
  tf_event e;
  (void)client;
  memset(&e, 0, sizeof(e));
  e.type = event->type;
  if (event->achievement) {
    e.has_achievement = 1;
    fill(&e.achievement, event->achievement, NULL);
  }
  if (event->server_error) {
    e.text = event->server_error->error_message;
    e.api = event->server_error->api;
    e.result = event->server_error->result;
  }
  if (event->subset)
    e.text = event->subset->title;
  s.told(&e);
}

static void done(int result, const char* error, rc_client_t* client, void* userdata) {
  (void)client;
  ((tf_done)userdata)(result, error);
}

TF const char* tfra_version(void) { return rc_version_string(); }

/* The sizes of the structures above, for the program to check its own. */
TF int32_t tfra_size(int32_t which) {
  return which == 0 ? (int32_t)sizeof(tf_achievement) : which == 1 ? (int32_t)sizeof(tf_event) : (int32_t)sizeof(tf_game);
}

TF rc_client_t* tfra_create(tf_read read, tf_call call, tf_told told, tf_log log) {
  rc_client_t* client;
  s.read = read;
  s.call = call;
  s.told = told;
  s.log = log;
  client = rc_client_create(read_memory, server_call);
  if (!client)
    return NULL;
  rc_client_set_hardcore_enabled(client, 0);   /* (their rule for the ports: at once, and never 1) */
  rc_client_set_event_handler(client, event_handler);
  rc_client_enable_logging(client, RC_CLIENT_LOG_LEVEL_INFO, log_message);
  return client;
}

TF void tfra_destroy(rc_client_t* client) { rc_client_destroy(client); }
TF void tfra_host(rc_client_t* client, const char* host) { rc_client_set_host(client, host); }

/* What the server answered to a call (status 0: no answer, body the reason; it may be asked again). */
TF void tfra_answer(void* answer, void* data, int32_t status, const char* body, int32_t length) {
  rc_api_server_response_t response;
  memset(&response, 0, sizeof(response));
  response.body = body;
  response.body_length = (size_t)length;
  response.http_status_code = status != 0 ? status : RC_API_SERVER_RESPONSE_RETRYABLE_CLIENT_ERROR;
  ((rc_client_server_callback_t)answer)(&response, data);
}

TF void tfra_login(rc_client_t* client, const char* user, const char* token, tf_done told) {
  rc_client_begin_login_with_token(client, user, token, done, (void*)told);
}

TF void tfra_load(rc_client_t* client, const char* hash, tf_done told) {
  rc_client_begin_load_game(client, hash, done, (void*)told);
}

TF void tfra_unload(rc_client_t* client) { rc_client_unload_game(client); }
TF int32_t tfra_loaded(rc_client_t* client) { return rc_client_is_game_loaded(client); }
TF void tfra_frame(rc_client_t* client) { rc_client_do_frame(client); }
TF void tfra_idle(rc_client_t* client) { rc_client_idle(client); }
TF void tfra_reset(rc_client_t* client) { rc_client_reset(client); }

TF int32_t tfra_progress_size(rc_client_t* client) { return (int32_t)rc_client_progress_size(client); }
TF int32_t tfra_progress_save(rc_client_t* client, uint8_t* buffer, int32_t size) {
  return rc_client_serialize_progress_sized(client, buffer, (size_t)size);
}
TF int32_t tfra_progress_load(rc_client_t* client, const uint8_t* buffer, int32_t size) {
  return rc_client_deserialize_progress_sized(client, buffer, (size_t)size);
}

TF int32_t tfra_game(rc_client_t* client, tf_game* to) {
  const rc_client_game_t* game = rc_client_get_game_info(client);
  rc_client_user_game_summary_t sum;
  memset(to, 0, sizeof(*to));
  if (!game)
    return 0;
  rc_client_get_user_game_summary(client, &sum);
  to->title = game->title;
  to->badge_url = game->badge_url;
  to->hash = game->hash;
  to->id = game->id;
  to->total = sum.num_core_achievements;
  to->unlocked = sum.num_unlocked_achievements;
  to->unsupported = sum.num_unsupported_achievements;
  to->points = sum.points_core;
  to->points_unlocked = sum.points_unlocked;
  return 1;
}

/* Each achievement of the set, in the order of a list by progress (its group: label, bucket). */
TF void tfra_list(rc_client_t* client, tf_visit visit) {
  uint32_t i, j;
  tf_achievement a;
  rc_client_achievement_list_t* list = rc_client_create_achievement_list(client, RC_CLIENT_ACHIEVEMENT_CATEGORY_CORE, RC_CLIENT_ACHIEVEMENT_LIST_GROUPING_PROGRESS);
  if (!list)
    return;
  for (i = 0; i < list->num_buckets; i++)
    for (j = 0; j < list->buckets[i].num_achievements; j++) {
      fill(&a, list->buckets[i].achievements[j], list->buckets[i].label);
      a.bucket = list->buckets[i].bucket_type;
      visit(&a);
    }
  rc_client_destroy_achievement_list(list);
}

TF int32_t tfra_presence(rc_client_t* client, char* buffer, int32_t size) {
  return rc_client_has_rich_presence(client) ? (int32_t)rc_client_get_rich_presence_message(client, buffer, (size_t)size) : 0;
}
