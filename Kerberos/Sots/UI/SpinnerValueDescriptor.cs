// Decompiled with JetBrains decompiler
// Type: Kerberos.Sots.UI.SpinnerValueDescriptor
// Assembly: sots2_managed, Version=2.0.25104.1, Culture=neutral, PublicKeyToken=null
// MVID: 7BEBB796-D765-47D7-AFD1-D31EAC2170CD
// Assembly location: D:\Games\Sword of the Stars II Enhanced Edition\bin\x86\sots2_managed.dll

using System;

namespace Kerberos.Sots.UI
{
	public struct SpinnerValueDescriptor
	{
		public double min;
		public double max;
		public double rateOfChange;

		// What the arrows could reach. Anything that isn't a number becomes the lowest.
		public double Clamp(double value)
		{
			return value >= this.min ? Math.Min(value, this.max) : this.min;
		}
	}
}
