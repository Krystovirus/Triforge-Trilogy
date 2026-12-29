using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Triforge.Zelda1.Actors;

namespace Triforge.Zelda1.IO;

[GeneratedCode("System.Text.Json.SourceGeneration", "9.0.14.31522")]
internal class JsonTypeInfos : JsonSerializerContext, IJsonTypeInfoResolver
{
	private JsonTypeInfo<bool>? _Boolean;

	private JsonTypeInfo<Dictionary<DamageType, long>>? _DictionaryDamageTypeInt64;

	private JsonTypeInfo<Dictionary<ObjType, int>>? _DictionaryObjTypeInt32;

	private JsonTypeInfo<Dictionary<ObjType, long>>? _DictionaryObjTypeInt64;

	private JsonTypeInfo<Dictionary<Direction, bool>>? _DictionaryDirectionBoolean;

	private JsonTypeInfo<Dictionary<ItemSlot, int>>? _DictionaryItemSlotInt32;

	private JsonTypeInfo<List<PlayerProfile>>? _ListPlayerProfile;

	private JsonTypeInfo<List<RoomFlags>>? _ListRoomFlags;

	private JsonTypeInfo<Guid>? _Guid;

	private JsonTypeInfo<DamageType>? _DamageType;

	private JsonTypeInfo<ObjType>? _ObjType;

	private JsonTypeInfo<Direction>? _Direction;

	private JsonTypeInfo<ItemSlot>? _ItemSlot;

	private JsonTypeInfo<PlayerProfile>? _PlayerProfile;

	private JsonTypeInfo<PlayerProfiles>? _PlayerProfiles;

	private JsonTypeInfo<PlayerStatistics>? _PlayerStatistics;

	private JsonTypeInfo<RoomFlags>? _RoomFlags;

	private JsonTypeInfo<RoomMap>? _RoomMap;

	private JsonTypeInfo<int>? _Int32;

	private JsonTypeInfo<long>? _Int64;

	private JsonTypeInfo<string>? _String;

	private static readonly JsonSerializerOptions s_defaultOptions = new JsonSerializerOptions
	{
		WriteIndented = true
	};

	private const BindingFlags InstanceMemberBindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly JsonEncodedText PropName_Version = JsonEncodedText.Encode("Version");

	private static readonly JsonEncodedText PropName_Id = JsonEncodedText.Encode("Id");

	private static readonly JsonEncodedText PropName_Name = JsonEncodedText.Encode("Name");

	private static readonly JsonEncodedText PropName_Index = JsonEncodedText.Encode("Index");

	private static readonly JsonEncodedText PropName_Quest = JsonEncodedText.Encode("Quest");

	private static readonly JsonEncodedText PropName_Deaths = JsonEncodedText.Encode("Deaths");

	private static readonly JsonEncodedText PropName_SelectedItem = JsonEncodedText.Encode("SelectedItem");

	private static readonly JsonEncodedText PropName_Items = JsonEncodedText.Encode("Items");

	private static readonly JsonEncodedText PropName_Statistics = JsonEncodedText.Encode("Statistics");

	private static readonly JsonEncodedText PropName_UsedCheats = JsonEncodedText.Encode("UsedCheats");

	private static readonly JsonEncodedText PropName_RoomFlags = JsonEncodedText.Encode("RoomFlags");

	private static readonly JsonEncodedText PropName_Profiles = JsonEncodedText.Encode("Profiles");

	private static readonly JsonEncodedText PropName_Kills = JsonEncodedText.Encode("Kills");

	private static readonly JsonEncodedText PropName_ItemUses = JsonEncodedText.Encode("ItemUses");

	private static readonly JsonEncodedText PropName_DamageDone = JsonEncodedText.Encode("DamageDone");

	private static readonly JsonEncodedText PropName_DamageTaken = JsonEncodedText.Encode("DamageTaken");

	private static readonly JsonEncodedText PropName_SaveCount = JsonEncodedText.Encode("SaveCount");

	private static readonly JsonEncodedText PropName_UWWallsBombed = JsonEncodedText.Encode("UWWallsBombed");

	private static readonly JsonEncodedText PropName_TreesBurned = JsonEncodedText.Encode("TreesBurned");

	private static readonly JsonEncodedText PropName_OWBlocksBombed = JsonEncodedText.Encode("OWBlocksBombed");

	private static readonly JsonEncodedText PropName_RupeesCollected = JsonEncodedText.Encode("RupeesCollected");

	private static readonly JsonEncodedText PropName_RupeesSpent = JsonEncodedText.Encode("RupeesSpent");

	private static readonly JsonEncodedText PropName_RoomMap = JsonEncodedText.Encode("RoomMap");

	private static readonly JsonEncodedText PropName_RoomX = JsonEncodedText.Encode("RoomX");

	private static readonly JsonEncodedText PropName_RoomY = JsonEncodedText.Encode("RoomY");

	private static readonly JsonEncodedText PropName_ItemState = JsonEncodedText.Encode("ItemState");

	private static readonly JsonEncodedText PropName_ShortcutState = JsonEncodedText.Encode("ShortcutState");

	private static readonly JsonEncodedText PropName_SecretState = JsonEncodedText.Encode("SecretState");

	private static readonly JsonEncodedText PropName_VisitState = JsonEncodedText.Encode("VisitState");

	private static readonly JsonEncodedText PropName_DoorState = JsonEncodedText.Encode("DoorState");

	private static readonly JsonEncodedText PropName_ObjectCount = JsonEncodedText.Encode("ObjectCount");

	public JsonTypeInfo<bool> Boolean => _Boolean ?? (_Boolean = (JsonTypeInfo<bool>)base.Options.GetTypeInfo(typeof(bool)));

	public JsonTypeInfo<Dictionary<DamageType, long>> DictionaryDamageTypeInt64 => _DictionaryDamageTypeInt64 ?? (_DictionaryDamageTypeInt64 = (JsonTypeInfo<Dictionary<DamageType, long>>)base.Options.GetTypeInfo(typeof(Dictionary<DamageType, long>)));

	public JsonTypeInfo<Dictionary<ObjType, int>> DictionaryObjTypeInt32 => _DictionaryObjTypeInt32 ?? (_DictionaryObjTypeInt32 = (JsonTypeInfo<Dictionary<ObjType, int>>)base.Options.GetTypeInfo(typeof(Dictionary<ObjType, int>)));

	public JsonTypeInfo<Dictionary<ObjType, long>> DictionaryObjTypeInt64 => _DictionaryObjTypeInt64 ?? (_DictionaryObjTypeInt64 = (JsonTypeInfo<Dictionary<ObjType, long>>)base.Options.GetTypeInfo(typeof(Dictionary<ObjType, long>)));

	public JsonTypeInfo<Dictionary<Direction, bool>> DictionaryDirectionBoolean => _DictionaryDirectionBoolean ?? (_DictionaryDirectionBoolean = (JsonTypeInfo<Dictionary<Direction, bool>>)base.Options.GetTypeInfo(typeof(Dictionary<Direction, bool>)));

	public JsonTypeInfo<Dictionary<ItemSlot, int>> DictionaryItemSlotInt32 => _DictionaryItemSlotInt32 ?? (_DictionaryItemSlotInt32 = (JsonTypeInfo<Dictionary<ItemSlot, int>>)base.Options.GetTypeInfo(typeof(Dictionary<ItemSlot, int>)));

	public JsonTypeInfo<List<PlayerProfile>> ListPlayerProfile => _ListPlayerProfile ?? (_ListPlayerProfile = (JsonTypeInfo<List<PlayerProfile>>)base.Options.GetTypeInfo(typeof(List<PlayerProfile>)));

	public JsonTypeInfo<List<RoomFlags>> ListRoomFlags => _ListRoomFlags ?? (_ListRoomFlags = (JsonTypeInfo<List<RoomFlags>>)base.Options.GetTypeInfo(typeof(List<RoomFlags>)));

	public JsonTypeInfo<Guid> Guid => _Guid ?? (_Guid = (JsonTypeInfo<Guid>)base.Options.GetTypeInfo(typeof(Guid)));

	public JsonTypeInfo<DamageType> DamageType => _DamageType ?? (_DamageType = (JsonTypeInfo<DamageType>)base.Options.GetTypeInfo(typeof(DamageType)));

	public JsonTypeInfo<ObjType> ObjType => _ObjType ?? (_ObjType = (JsonTypeInfo<ObjType>)base.Options.GetTypeInfo(typeof(ObjType)));

	public JsonTypeInfo<Direction> Direction => _Direction ?? (_Direction = (JsonTypeInfo<Direction>)base.Options.GetTypeInfo(typeof(Direction)));

	public JsonTypeInfo<ItemSlot> ItemSlot => _ItemSlot ?? (_ItemSlot = (JsonTypeInfo<ItemSlot>)base.Options.GetTypeInfo(typeof(ItemSlot)));

	public JsonTypeInfo<PlayerProfile> PlayerProfile => _PlayerProfile ?? (_PlayerProfile = (JsonTypeInfo<PlayerProfile>)base.Options.GetTypeInfo(typeof(PlayerProfile)));

	public JsonTypeInfo<PlayerProfiles> PlayerProfiles => _PlayerProfiles ?? (_PlayerProfiles = (JsonTypeInfo<PlayerProfiles>)base.Options.GetTypeInfo(typeof(PlayerProfiles)));

	public JsonTypeInfo<PlayerStatistics> PlayerStatistics => _PlayerStatistics ?? (_PlayerStatistics = (JsonTypeInfo<PlayerStatistics>)base.Options.GetTypeInfo(typeof(PlayerStatistics)));

	public JsonTypeInfo<RoomFlags> RoomFlags => _RoomFlags ?? (_RoomFlags = (JsonTypeInfo<RoomFlags>)base.Options.GetTypeInfo(typeof(RoomFlags)));

	public JsonTypeInfo<RoomMap> RoomMap => _RoomMap ?? (_RoomMap = (JsonTypeInfo<RoomMap>)base.Options.GetTypeInfo(typeof(RoomMap)));

	public JsonTypeInfo<int> Int32 => _Int32 ?? (_Int32 = (JsonTypeInfo<int>)base.Options.GetTypeInfo(typeof(int)));

	public JsonTypeInfo<long> Int64 => _Int64 ?? (_Int64 = (JsonTypeInfo<long>)base.Options.GetTypeInfo(typeof(long)));

	public JsonTypeInfo<string> String => _String ?? (_String = (JsonTypeInfo<string>)base.Options.GetTypeInfo(typeof(string)));

	public static JsonTypeInfos Default { get; } = new JsonTypeInfos(new JsonSerializerOptions(s_defaultOptions));


	protected override JsonSerializerOptions? GeneratedSerializerOptions { get; } = s_defaultOptions;


	private JsonTypeInfo<bool> Create_Boolean(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<bool> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<bool>(options, JsonMetadataServices.BooleanConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<Dictionary<DamageType, long>> Create_DictionaryDamageTypeInt64(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Dictionary<DamageType, long>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<Dictionary<DamageType, long>> collectionInfo = new JsonCollectionInfoValues<Dictionary<DamageType, long>>
			{
				ObjectCreator = () => new Dictionary<DamageType, long>(),
				SerializeHandler = null
			};
			jsonTypeInfo = JsonMetadataServices.CreateDictionaryInfo<Dictionary<DamageType, long>, DamageType, long>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<Dictionary<ObjType, int>> Create_DictionaryObjTypeInt32(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Dictionary<ObjType, int>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<Dictionary<ObjType, int>> collectionInfo = new JsonCollectionInfoValues<Dictionary<ObjType, int>>
			{
				ObjectCreator = () => new Dictionary<ObjType, int>(),
				SerializeHandler = null
			};
			jsonTypeInfo = JsonMetadataServices.CreateDictionaryInfo<Dictionary<ObjType, int>, ObjType, int>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<Dictionary<ObjType, long>> Create_DictionaryObjTypeInt64(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Dictionary<ObjType, long>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<Dictionary<ObjType, long>> collectionInfo = new JsonCollectionInfoValues<Dictionary<ObjType, long>>
			{
				ObjectCreator = () => new Dictionary<ObjType, long>(),
				SerializeHandler = null
			};
			jsonTypeInfo = JsonMetadataServices.CreateDictionaryInfo<Dictionary<ObjType, long>, ObjType, long>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<Dictionary<Direction, bool>> Create_DictionaryDirectionBoolean(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Dictionary<Direction, bool>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<Dictionary<Direction, bool>> collectionInfo = new JsonCollectionInfoValues<Dictionary<Direction, bool>>
			{
				ObjectCreator = () => new Dictionary<Direction, bool>(),
				SerializeHandler = null
			};
			jsonTypeInfo = JsonMetadataServices.CreateDictionaryInfo<Dictionary<Direction, bool>, Direction, bool>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<Dictionary<ItemSlot, int>> Create_DictionaryItemSlotInt32(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Dictionary<ItemSlot, int>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<Dictionary<ItemSlot, int>> collectionInfo = new JsonCollectionInfoValues<Dictionary<ItemSlot, int>>
			{
				ObjectCreator = () => new Dictionary<ItemSlot, int>(),
				SerializeHandler = null
			};
			jsonTypeInfo = JsonMetadataServices.CreateDictionaryInfo<Dictionary<ItemSlot, int>, ItemSlot, int>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<List<PlayerProfile>> Create_ListPlayerProfile(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<List<PlayerProfile>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<List<PlayerProfile>> collectionInfo = new JsonCollectionInfoValues<List<PlayerProfile>>
			{
				ObjectCreator = () => new List<PlayerProfile>(),
				SerializeHandler = ListPlayerProfileSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateListInfo<List<PlayerProfile>, PlayerProfile>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void ListPlayerProfileSerializeHandler(Utf8JsonWriter writer, List<PlayerProfile>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Count; i++)
		{
			PlayerProfileSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<List<RoomFlags>> Create_ListRoomFlags(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<List<RoomFlags>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<List<RoomFlags>> collectionInfo = new JsonCollectionInfoValues<List<RoomFlags>>
			{
				ObjectCreator = () => new List<RoomFlags>(),
				SerializeHandler = ListRoomFlagsSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateListInfo<List<RoomFlags>, RoomFlags>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void ListRoomFlagsSerializeHandler(Utf8JsonWriter writer, List<RoomFlags>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Count; i++)
		{
			RoomFlagsSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<Guid> Create_Guid(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Guid> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<Guid>(options, JsonMetadataServices.GuidConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<DamageType> Create_DamageType(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<DamageType> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<DamageType>(options, JsonMetadataServices.GetEnumConverter<DamageType>(options));
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<ObjType> Create_ObjType(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ObjType> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<ObjType>(options, JsonMetadataServices.GetEnumConverter<ObjType>(options));
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<Direction> Create_Direction(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Direction> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<Direction>(options, JsonMetadataServices.GetEnumConverter<Direction>(options));
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<ItemSlot> Create_ItemSlot(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ItemSlot> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<ItemSlot>(options, JsonMetadataServices.GetEnumConverter<ItemSlot>(options));
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<PlayerProfile> Create_PlayerProfile(JsonSerializerOptions options)
	{
		JsonSerializerOptions options2 = options;
		if (!TryGetTypeInfoForRuntimeCustomConverter(options2, out JsonTypeInfo<PlayerProfile> jsonTypeInfo))
		{
			JsonObjectInfoValues<PlayerProfile> objectInfo = new JsonObjectInfoValues<PlayerProfile>
			{
				ObjectCreator = () => new PlayerProfile(),
				ObjectWithParameterizedConstructorCreator = null,
				PropertyMetadataInitializer = (JsonSerializerContext _) => PlayerProfilePropInit(options2),
				ConstructorParameterMetadataInitializer = null,
				ConstructorAttributeProviderFactory = () => typeof(PlayerProfile).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.Empty<Type>(), null),
				SerializeHandler = PlayerProfileSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options2, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PlayerProfilePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[12];
		JsonPropertyInfoValues<int> propertyInfo = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerProfile),
			Converter = null,
			Getter = (object obj) => ((PlayerProfile)obj).Version,
			Setter = delegate(object obj, int value)
			{
				((PlayerProfile)obj).Version = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Version",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerProfile).GetProperty("Version", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<Guid> propertyInfo2 = new JsonPropertyInfoValues<Guid>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerProfile),
			Converter = null,
			Getter = (object obj) => ((PlayerProfile)obj).Id,
			Setter = delegate(object obj, Guid value)
			{
				((PlayerProfile)obj).Id = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Id",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerProfile).GetProperty("Id", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(Guid), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerProfile),
			Converter = null,
			Getter = (object obj) => ((PlayerProfile)obj).Name,
			Setter = delegate(object obj, string? value)
			{
				((PlayerProfile)obj).Name = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerProfile).GetProperty("Name", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<int> propertyInfo4 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerProfile),
			Converter = null,
			Getter = (object obj) => ((PlayerProfile)obj).Index,
			Setter = delegate(object obj, int value)
			{
				((PlayerProfile)obj).Index = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Index",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerProfile).GetProperty("Index", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<int> propertyInfo5 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerProfile),
			Converter = null,
			Getter = (object obj) => ((PlayerProfile)obj).Quest,
			Setter = delegate(object obj, int value)
			{
				((PlayerProfile)obj).Quest = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Quest",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerProfile).GetProperty("Quest", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<int> propertyInfo6 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerProfile),
			Converter = null,
			Getter = (object obj) => ((PlayerProfile)obj).Deaths,
			Setter = delegate(object obj, int value)
			{
				((PlayerProfile)obj).Deaths = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Deaths",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerProfile).GetProperty("Deaths", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<ItemSlot> propertyInfo7 = new JsonPropertyInfoValues<ItemSlot>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerProfile),
			Converter = null,
			Getter = (object obj) => ((PlayerProfile)obj).SelectedItem,
			Setter = delegate(object obj, ItemSlot value)
			{
				((PlayerProfile)obj).SelectedItem = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "SelectedItem",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerProfile).GetProperty("SelectedItem", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(ItemSlot), Array.Empty<Type>(), null)
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		JsonPropertyInfoValues<int> propertyInfo8 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerProfile),
			Converter = null,
			Getter = null,
			Setter = null,
			IgnoreCondition = JsonIgnoreCondition.Always,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Hearts",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerProfile).GetProperty("Hearts", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[7] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo8);
		JsonPropertyInfoValues<Dictionary<ItemSlot, int>> propertyInfo9 = new JsonPropertyInfoValues<Dictionary<ItemSlot, int>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerProfile),
			Converter = null,
			Getter = (object obj) => ((PlayerProfile)obj).Items,
			Setter = delegate(object obj, Dictionary<ItemSlot, int>? value)
			{
				((PlayerProfile)obj).Items = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Items",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerProfile).GetProperty("Items", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(Dictionary<ItemSlot, int>), Array.Empty<Type>(), null)
		};
		array[8] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo9);
		array[8].IsGetNullable = false;
		array[8].IsSetNullable = false;
		JsonPropertyInfoValues<PlayerStatistics> propertyInfo10 = new JsonPropertyInfoValues<PlayerStatistics>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerProfile),
			Converter = null,
			Getter = (object obj) => ((PlayerProfile)obj).Statistics,
			Setter = delegate(object obj, PlayerStatistics? value)
			{
				((PlayerProfile)obj).Statistics = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Statistics",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerProfile).GetProperty("Statistics", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(PlayerStatistics), Array.Empty<Type>(), null)
		};
		array[9] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo10);
		array[9].IsGetNullable = false;
		array[9].IsSetNullable = false;
		JsonPropertyInfoValues<int> propertyInfo11 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerProfile),
			Converter = null,
			Getter = (object obj) => ((PlayerProfile)obj).UsedCheats,
			Setter = delegate(object obj, int value)
			{
				((PlayerProfile)obj).UsedCheats = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "UsedCheats",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerProfile).GetProperty("UsedCheats", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[10] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo11);
		JsonPropertyInfoValues<List<RoomFlags>> propertyInfo12 = new JsonPropertyInfoValues<List<RoomFlags>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerProfile),
			Converter = null,
			Getter = (object obj) => ((PlayerProfile)obj).RoomFlags,
			Setter = delegate(object obj, List<RoomFlags>? value)
			{
				((PlayerProfile)obj).RoomFlags = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RoomFlags",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerProfile).GetProperty("RoomFlags", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(List<RoomFlags>), Array.Empty<Type>(), null)
		};
		array[11] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo12);
		array[11].IsGetNullable = false;
		array[11].IsSetNullable = false;
		return array;
	}

	private void PlayerProfileSerializeHandler(Utf8JsonWriter writer, PlayerProfile? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_Version, value.Version);
		writer.WriteString(PropName_Id, value.Id);
		writer.WriteString(PropName_Name, value.Name);
		writer.WriteNumber(PropName_Index, value.Index);
		writer.WriteNumber(PropName_Quest, value.Quest);
		writer.WriteNumber(PropName_Deaths, value.Deaths);
		writer.WritePropertyName(PropName_SelectedItem);
		JsonSerializer.Serialize(writer, value.SelectedItem, ItemSlot);
		writer.WritePropertyName(PropName_Items);
		JsonSerializer.Serialize(writer, value.Items, DictionaryItemSlotInt32);
		writer.WritePropertyName(PropName_Statistics);
		PlayerStatisticsSerializeHandler(writer, value.Statistics);
		writer.WriteNumber(PropName_UsedCheats, value.UsedCheats);
		writer.WritePropertyName(PropName_RoomFlags);
		ListRoomFlagsSerializeHandler(writer, value.RoomFlags);
		writer.WriteEndObject();
	}

	private JsonTypeInfo<PlayerProfiles> Create_PlayerProfiles(JsonSerializerOptions options)
	{
		JsonSerializerOptions options2 = options;
		if (!TryGetTypeInfoForRuntimeCustomConverter(options2, out JsonTypeInfo<PlayerProfiles> jsonTypeInfo))
		{
			JsonObjectInfoValues<PlayerProfiles> objectInfo = new JsonObjectInfoValues<PlayerProfiles>
			{
				ObjectCreator = () => new PlayerProfiles(),
				ObjectWithParameterizedConstructorCreator = null,
				PropertyMetadataInitializer = (JsonSerializerContext _) => PlayerProfilesPropInit(options2),
				ConstructorParameterMetadataInitializer = null,
				ConstructorAttributeProviderFactory = () => typeof(PlayerProfiles).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.Empty<Type>(), null),
				SerializeHandler = PlayerProfilesSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options2, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PlayerProfilesPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<int> propertyInfo = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerProfiles),
			Converter = null,
			Getter = (object obj) => ((PlayerProfiles)obj).Version,
			Setter = delegate(object obj, int value)
			{
				((PlayerProfiles)obj).Version = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Version",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerProfiles).GetProperty("Version", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<List<PlayerProfile>> propertyInfo2 = new JsonPropertyInfoValues<List<PlayerProfile>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerProfiles),
			Converter = null,
			Getter = (object obj) => ((PlayerProfiles)obj).Profiles,
			Setter = delegate(object obj, List<PlayerProfile>? value)
			{
				((PlayerProfiles)obj).Profiles = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Profiles",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerProfiles).GetProperty("Profiles", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(List<PlayerProfile>), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		return array;
	}

	private void PlayerProfilesSerializeHandler(Utf8JsonWriter writer, PlayerProfiles? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_Version, value.Version);
		writer.WritePropertyName(PropName_Profiles);
		ListPlayerProfileSerializeHandler(writer, value.Profiles);
		writer.WriteEndObject();
	}

	private JsonTypeInfo<PlayerStatistics> Create_PlayerStatistics(JsonSerializerOptions options)
	{
		JsonSerializerOptions options2 = options;
		if (!TryGetTypeInfoForRuntimeCustomConverter(options2, out JsonTypeInfo<PlayerStatistics> jsonTypeInfo))
		{
			JsonObjectInfoValues<PlayerStatistics> objectInfo = new JsonObjectInfoValues<PlayerStatistics>
			{
				ObjectCreator = () => new PlayerStatistics(),
				ObjectWithParameterizedConstructorCreator = null,
				PropertyMetadataInitializer = (JsonSerializerContext _) => PlayerStatisticsPropInit(options2),
				ConstructorParameterMetadataInitializer = null,
				ConstructorAttributeProviderFactory = () => typeof(PlayerStatistics).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.Empty<Type>(), null),
				SerializeHandler = PlayerStatisticsSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options2, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PlayerStatisticsPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[11];
		JsonPropertyInfoValues<int> propertyInfo = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerStatistics),
			Converter = null,
			Getter = (object obj) => ((PlayerStatistics)obj).Version,
			Setter = delegate(object obj, int value)
			{
				((PlayerStatistics)obj).Version = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Version",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerStatistics).GetProperty("Version", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<Dictionary<ObjType, int>> propertyInfo2 = new JsonPropertyInfoValues<Dictionary<ObjType, int>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerStatistics),
			Converter = null,
			Getter = (object obj) => ((PlayerStatistics)obj).Kills,
			Setter = delegate(object obj, Dictionary<ObjType, int>? value)
			{
				((PlayerStatistics)obj).Kills = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Kills",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerStatistics).GetProperty("Kills", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(Dictionary<ObjType, int>), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		JsonPropertyInfoValues<Dictionary<ItemSlot, int>> propertyInfo3 = new JsonPropertyInfoValues<Dictionary<ItemSlot, int>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerStatistics),
			Converter = null,
			Getter = (object obj) => ((PlayerStatistics)obj).ItemUses,
			Setter = delegate(object obj, Dictionary<ItemSlot, int>? value)
			{
				((PlayerStatistics)obj).ItemUses = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ItemUses",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerStatistics).GetProperty("ItemUses", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(Dictionary<ItemSlot, int>), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		array[2].IsGetNullable = false;
		array[2].IsSetNullable = false;
		JsonPropertyInfoValues<Dictionary<DamageType, long>> propertyInfo4 = new JsonPropertyInfoValues<Dictionary<DamageType, long>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerStatistics),
			Converter = null,
			Getter = (object obj) => ((PlayerStatistics)obj).DamageDone,
			Setter = delegate(object obj, Dictionary<DamageType, long>? value)
			{
				((PlayerStatistics)obj).DamageDone = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DamageDone",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerStatistics).GetProperty("DamageDone", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(Dictionary<DamageType, long>), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		array[3].IsGetNullable = false;
		array[3].IsSetNullable = false;
		JsonPropertyInfoValues<Dictionary<ObjType, long>> propertyInfo5 = new JsonPropertyInfoValues<Dictionary<ObjType, long>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerStatistics),
			Converter = null,
			Getter = (object obj) => ((PlayerStatistics)obj).DamageTaken,
			Setter = delegate(object obj, Dictionary<ObjType, long>? value)
			{
				((PlayerStatistics)obj).DamageTaken = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DamageTaken",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerStatistics).GetProperty("DamageTaken", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(Dictionary<ObjType, long>), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		array[4].IsGetNullable = false;
		array[4].IsSetNullable = false;
		JsonPropertyInfoValues<int> propertyInfo6 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerStatistics),
			Converter = null,
			Getter = (object obj) => ((PlayerStatistics)obj).SaveCount,
			Setter = delegate(object obj, int value)
			{
				((PlayerStatistics)obj).SaveCount = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "SaveCount",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerStatistics).GetProperty("SaveCount", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<int> propertyInfo7 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerStatistics),
			Converter = null,
			Getter = (object obj) => ((PlayerStatistics)obj).UWWallsBombed,
			Setter = delegate(object obj, int value)
			{
				((PlayerStatistics)obj).UWWallsBombed = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "UWWallsBombed",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerStatistics).GetProperty("UWWallsBombed", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		JsonPropertyInfoValues<int> propertyInfo8 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerStatistics),
			Converter = null,
			Getter = (object obj) => ((PlayerStatistics)obj).TreesBurned,
			Setter = delegate(object obj, int value)
			{
				((PlayerStatistics)obj).TreesBurned = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "TreesBurned",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerStatistics).GetProperty("TreesBurned", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[7] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo8);
		JsonPropertyInfoValues<int> propertyInfo9 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerStatistics),
			Converter = null,
			Getter = (object obj) => ((PlayerStatistics)obj).OWBlocksBombed,
			Setter = delegate(object obj, int value)
			{
				((PlayerStatistics)obj).OWBlocksBombed = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "OWBlocksBombed",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerStatistics).GetProperty("OWBlocksBombed", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[8] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo9);
		JsonPropertyInfoValues<long> propertyInfo10 = new JsonPropertyInfoValues<long>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerStatistics),
			Converter = null,
			Getter = (object obj) => ((PlayerStatistics)obj).RupeesCollected,
			Setter = delegate(object obj, long value)
			{
				((PlayerStatistics)obj).RupeesCollected = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RupeesCollected",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerStatistics).GetProperty("RupeesCollected", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(long), Array.Empty<Type>(), null)
		};
		array[9] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo10);
		JsonPropertyInfoValues<long> propertyInfo11 = new JsonPropertyInfoValues<long>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PlayerStatistics),
			Converter = null,
			Getter = (object obj) => ((PlayerStatistics)obj).RupeesSpent,
			Setter = delegate(object obj, long value)
			{
				((PlayerStatistics)obj).RupeesSpent = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RupeesSpent",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(PlayerStatistics).GetProperty("RupeesSpent", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(long), Array.Empty<Type>(), null)
		};
		array[10] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo11);
		return array;
	}

	private void PlayerStatisticsSerializeHandler(Utf8JsonWriter writer, PlayerStatistics? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_Version, value.Version);
		writer.WritePropertyName(PropName_Kills);
		JsonSerializer.Serialize(writer, value.Kills, DictionaryObjTypeInt32);
		writer.WritePropertyName(PropName_ItemUses);
		JsonSerializer.Serialize(writer, value.ItemUses, DictionaryItemSlotInt32);
		writer.WritePropertyName(PropName_DamageDone);
		JsonSerializer.Serialize(writer, value.DamageDone, DictionaryDamageTypeInt64);
		writer.WritePropertyName(PropName_DamageTaken);
		JsonSerializer.Serialize(writer, value.DamageTaken, DictionaryObjTypeInt64);
		writer.WriteNumber(PropName_SaveCount, value.SaveCount);
		writer.WriteNumber(PropName_UWWallsBombed, value.UWWallsBombed);
		writer.WriteNumber(PropName_TreesBurned, value.TreesBurned);
		writer.WriteNumber(PropName_OWBlocksBombed, value.OWBlocksBombed);
		writer.WriteNumber(PropName_RupeesCollected, value.RupeesCollected);
		writer.WriteNumber(PropName_RupeesSpent, value.RupeesSpent);
		writer.WriteEndObject();
	}

	private JsonTypeInfo<RoomFlags> Create_RoomFlags(JsonSerializerOptions options)
	{
		JsonSerializerOptions options2 = options;
		if (!TryGetTypeInfoForRuntimeCustomConverter(options2, out JsonTypeInfo<RoomFlags> jsonTypeInfo))
		{
			JsonObjectInfoValues<RoomFlags> objectInfo = new JsonObjectInfoValues<RoomFlags>
			{
				ObjectCreator = () => new RoomFlags(),
				ObjectWithParameterizedConstructorCreator = null,
				PropertyMetadataInitializer = (JsonSerializerContext _) => RoomFlagsPropInit(options2),
				ConstructorParameterMetadataInitializer = null,
				ConstructorAttributeProviderFactory = () => typeof(RoomFlags).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.Empty<Type>(), null),
				SerializeHandler = RoomFlagsSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options2, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] RoomFlagsPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[9];
		JsonPropertyInfoValues<RoomMap> propertyInfo = new JsonPropertyInfoValues<RoomMap>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(RoomFlags),
			Converter = null,
			Getter = (object obj) => ((RoomFlags)obj).RoomMap,
			Setter = delegate(object obj, RoomMap value)
			{
				((RoomFlags)obj).RoomMap = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RoomMap",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(RoomFlags).GetProperty("RoomMap", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(RoomMap), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<int> propertyInfo2 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(RoomFlags),
			Converter = null,
			Getter = (object obj) => ((RoomFlags)obj).RoomX,
			Setter = delegate(object obj, int value)
			{
				((RoomFlags)obj).RoomX = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RoomX",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(RoomFlags).GetProperty("RoomX", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<int> propertyInfo3 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(RoomFlags),
			Converter = null,
			Getter = (object obj) => ((RoomFlags)obj).RoomY,
			Setter = delegate(object obj, int value)
			{
				((RoomFlags)obj).RoomY = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RoomY",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(RoomFlags).GetProperty("RoomY", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<bool> propertyInfo4 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(RoomFlags),
			Converter = null,
			Getter = (object obj) => ((RoomFlags)obj).ItemState,
			Setter = delegate(object obj, bool value)
			{
				((RoomFlags)obj).ItemState = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ItemState",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(RoomFlags).GetProperty("ItemState", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<bool> propertyInfo5 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(RoomFlags),
			Converter = null,
			Getter = (object obj) => ((RoomFlags)obj).ShortcutState,
			Setter = delegate(object obj, bool value)
			{
				((RoomFlags)obj).ShortcutState = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ShortcutState",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(RoomFlags).GetProperty("ShortcutState", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<bool> propertyInfo6 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(RoomFlags),
			Converter = null,
			Getter = (object obj) => ((RoomFlags)obj).SecretState,
			Setter = delegate(object obj, bool value)
			{
				((RoomFlags)obj).SecretState = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "SecretState",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(RoomFlags).GetProperty("SecretState", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<bool> propertyInfo7 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(RoomFlags),
			Converter = null,
			Getter = (object obj) => ((RoomFlags)obj).VisitState,
			Setter = delegate(object obj, bool value)
			{
				((RoomFlags)obj).VisitState = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "VisitState",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(RoomFlags).GetProperty("VisitState", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		JsonPropertyInfoValues<Dictionary<Direction, bool>> propertyInfo8 = new JsonPropertyInfoValues<Dictionary<Direction, bool>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(RoomFlags),
			Converter = null,
			Getter = (object obj) => ((RoomFlags)obj).DoorState,
			Setter = delegate(object obj, Dictionary<Direction, bool>? value)
			{
				((RoomFlags)obj).DoorState = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DoorState",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(RoomFlags).GetProperty("DoorState", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(Dictionary<Direction, bool>), Array.Empty<Type>(), null)
		};
		array[7] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo8);
		array[7].IsGetNullable = false;
		array[7].IsSetNullable = false;
		JsonPropertyInfoValues<int> propertyInfo9 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(RoomFlags),
			Converter = null,
			Getter = (object obj) => ((RoomFlags)obj).ObjectCount,
			Setter = delegate(object obj, int value)
			{
				((RoomFlags)obj).ObjectCount = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ObjectCount",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(RoomFlags).GetProperty("ObjectCount", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[8] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo9);
		return array;
	}

	private void RoomFlagsSerializeHandler(Utf8JsonWriter writer, RoomFlags? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WritePropertyName(PropName_RoomMap);
		JsonSerializer.Serialize(writer, value.RoomMap, RoomMap);
		writer.WriteNumber(PropName_RoomX, value.RoomX);
		writer.WriteNumber(PropName_RoomY, value.RoomY);
		writer.WriteBoolean(PropName_ItemState, value.ItemState);
		writer.WriteBoolean(PropName_ShortcutState, value.ShortcutState);
		writer.WriteBoolean(PropName_SecretState, value.SecretState);
		writer.WriteBoolean(PropName_VisitState, value.VisitState);
		writer.WritePropertyName(PropName_DoorState);
		JsonSerializer.Serialize(writer, value.DoorState, DictionaryDirectionBoolean);
		writer.WriteNumber(PropName_ObjectCount, value.ObjectCount);
		writer.WriteEndObject();
	}

	private JsonTypeInfo<RoomMap> Create_RoomMap(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<RoomMap> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<RoomMap>(options, JsonMetadataServices.GetEnumConverter<RoomMap>(options));
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<int> Create_Int32(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<int> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<int>(options, JsonMetadataServices.Int32Converter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<long> Create_Int64(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<long> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<long>(options, JsonMetadataServices.Int64Converter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<string> Create_String(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<string> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<string>(options, JsonMetadataServices.StringConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	public JsonTypeInfos()
		: base(null)
	{
	}

	public JsonTypeInfos(JsonSerializerOptions options)
		: base(options)
	{
	}

	private static bool TryGetTypeInfoForRuntimeCustomConverter<TJsonMetadataType>(JsonSerializerOptions options, out JsonTypeInfo<TJsonMetadataType> jsonTypeInfo)
	{
		JsonConverter runtimeConverterForType = GetRuntimeConverterForType(typeof(TJsonMetadataType), options);
		if (runtimeConverterForType != null)
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<TJsonMetadataType>(options, runtimeConverterForType);
			return true;
		}
		jsonTypeInfo = null;
		return false;
	}

	private static JsonConverter? GetRuntimeConverterForType(Type type, JsonSerializerOptions options)
	{
		for (int i = 0; i < options.Converters.Count; i++)
		{
			JsonConverter jsonConverter = options.Converters[i];
			if (jsonConverter != null && jsonConverter.CanConvert(type))
			{
				return ExpandConverter(type, jsonConverter, options, false);
			}
		}
		return null;
	}

	private static JsonConverter ExpandConverter(Type type, JsonConverter converter, JsonSerializerOptions options, bool validateCanConvert = true)
	{
		if (validateCanConvert && !converter.CanConvert(type))
		{
			throw new InvalidOperationException($"The converter '{converter.GetType()}' is not compatible with the type '{type}'.");
		}
		if (converter is JsonConverterFactory jsonConverterFactory)
		{
			converter = jsonConverterFactory.CreateConverter(type, options);
			if (converter == null || converter is JsonConverterFactory)
			{
				throw new InvalidOperationException($"The converter '{jsonConverterFactory.GetType()}' cannot return null or a JsonConverterFactory instance.");
			}
		}
		return converter;
	}

	public override JsonTypeInfo? GetTypeInfo(Type type)
	{
		base.Options.TryGetTypeInfo(type, out JsonTypeInfo typeInfo);
		return typeInfo;
	}

	JsonTypeInfo? IJsonTypeInfoResolver.GetTypeInfo(Type type, JsonSerializerOptions options)
	{
		if (type == typeof(bool))
		{
			return Create_Boolean(options);
		}
		if (type == typeof(Dictionary<DamageType, long>))
		{
			return Create_DictionaryDamageTypeInt64(options);
		}
		if (type == typeof(Dictionary<ObjType, int>))
		{
			return Create_DictionaryObjTypeInt32(options);
		}
		if (type == typeof(Dictionary<ObjType, long>))
		{
			return Create_DictionaryObjTypeInt64(options);
		}
		if (type == typeof(Dictionary<Direction, bool>))
		{
			return Create_DictionaryDirectionBoolean(options);
		}
		if (type == typeof(Dictionary<ItemSlot, int>))
		{
			return Create_DictionaryItemSlotInt32(options);
		}
		if (type == typeof(List<PlayerProfile>))
		{
			return Create_ListPlayerProfile(options);
		}
		if (type == typeof(List<RoomFlags>))
		{
			return Create_ListRoomFlags(options);
		}
		if (type == typeof(Guid))
		{
			return Create_Guid(options);
		}
		if (type == typeof(DamageType))
		{
			return Create_DamageType(options);
		}
		if (type == typeof(ObjType))
		{
			return Create_ObjType(options);
		}
		if (type == typeof(Direction))
		{
			return Create_Direction(options);
		}
		if (type == typeof(ItemSlot))
		{
			return Create_ItemSlot(options);
		}
		if (type == typeof(PlayerProfile))
		{
			return Create_PlayerProfile(options);
		}
		if (type == typeof(PlayerProfiles))
		{
			return Create_PlayerProfiles(options);
		}
		if (type == typeof(PlayerStatistics))
		{
			return Create_PlayerStatistics(options);
		}
		if (type == typeof(RoomFlags))
		{
			return Create_RoomFlags(options);
		}
		if (type == typeof(RoomMap))
		{
			return Create_RoomMap(options);
		}
		if (type == typeof(int))
		{
			return Create_Int32(options);
		}
		if (type == typeof(long))
		{
			return Create_Int64(options);
		}
		if (type == typeof(string))
		{
			return Create_String(options);
		}
		return null;
	}
}
