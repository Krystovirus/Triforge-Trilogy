using System.Collections.Generic;
using Triforge.Zelda1.Actors;

namespace Triforge.Zelda1;

internal sealed class PlayerStatistics
{
	public int Version { get; set; }

	public Dictionary<ObjType, int> Kills { get; set; }

	public Dictionary<ItemSlot, int> ItemUses { get; set; }

	public Dictionary<DamageType, long> DamageDone { get; set; }

	public Dictionary<ObjType, long> DamageTaken { get; set; }

	public int SaveCount { get; set; }

	public int UWWallsBombed { get; set; }

	public int TreesBurned { get; set; }

	public int OWBlocksBombed { get; set; }

	public long RupeesCollected { get; set; }

	public long RupeesSpent { get; set; }

	public void Initialize()
	{
		if (Kills == null)
		{
			Dictionary<ObjType, int> dictionary2 = (Kills = new Dictionary<ObjType, int>());
		}
		if (DamageDone == null)
		{
			Dictionary<DamageType, long> dictionary4 = (DamageDone = new Dictionary<DamageType, long>());
		}
		if (ItemUses == null)
		{
			Dictionary<ItemSlot, int> dictionary6 = (ItemUses = new Dictionary<ItemSlot, int>());
		}
		if (DamageTaken == null)
		{
			Dictionary<ObjType, long> dictionary8 = (DamageTaken = new Dictionary<ObjType, long>());
		}
	}

	public void AddKill(ObjType type)
	{
		int value = Kills.GetValueOrDefault(type) + 1;
		Kills[type] = value;
	}

	public void AddItemUse(ItemSlot slot)
	{
		int value = ItemUses.GetValueOrDefault(slot) + 1;
		ItemUses[slot] = value;
	}

	public void DealDamage(CollisionContext context)
	{
		long value = DamageDone.GetValueOrDefault(context.DamageType) + context.Damage;
		DamageDone[context.DamageType] = value;
	}

	public void TakeDamage(Actor actor, int amount)
	{
		long value = DamageTaken.GetValueOrDefault(actor.ObjType) + amount;
		DamageTaken[actor.ObjType] = value;
	}
}
