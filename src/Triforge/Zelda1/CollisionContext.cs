using Triforge.Zelda1.Actors;

namespace Triforge.Zelda1;

internal sealed class CollisionContext
{
	public Point Distance;

	public ObjectSlot WeaponSlot { get; set; }

	public DamageType DamageType { get; set; }

	public int Damage { get; set; }

	public CollisionContext(ObjectSlot weaponSlot, DamageType damageType, int damage, Point distance)
	{
		WeaponSlot = weaponSlot;
		DamageType = damageType;
		Damage = damage;
		Distance = distance;
	}
}
