// Decompiled with JetBrains decompiler
// Type: Kerberos.Sots.Data.LimitationTreatyInfo
// Assembly: sots2_managed, Version=2.0.25104.1, Culture=neutral, PublicKeyToken=null
// MVID: 7BEBB796-D765-47D7-AFD1-D31EAC2170CD
// Assembly location: D:\Games\Sword of the Stars II Enhanced Edition\bin\x86\sots2_managed.dll

using Kerberos.Sots.ShipFramework;
using System.Linq;

namespace Kerberos.Sots.Data
{
	internal class LimitationTreatyInfo : TreatyInfo
	{
		public LimitationTreatyType LimitationType;
		public float LimitationAmount;
		public string LimitationGroup;

		// Weapon limits go by the weapon's file. Older saves have its place in the weapon list instead. Those were never checked, so they still aren't.
		public LogicalWeapon GetWeapon(AssetDatabase assetdb)
		{
			int number;
			if (int.TryParse(this.LimitationGroup, out number))
				return assetdb.Weapons.FirstOrDefault<LogicalWeapon>(x => x.UniqueWeaponID == number);
			return assetdb.Weapons.FirstOrDefault<LogicalWeapon>(x => x.FileName == this.LimitationGroup);
		}

		public string GetWeaponName(AssetDatabase assetdb)
		{
			LogicalWeapon weapon = this.GetWeapon(assetdb);
			return weapon != null ? weapon.Name : "?";
		}
	}
}
