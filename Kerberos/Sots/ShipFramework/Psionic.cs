// Decompiled with JetBrains decompiler
// Type: Kerberos.Sots.ShipFramework.Psionic
// Assembly: sots2_managed, Version=2.0.25104.1, Culture=neutral, PublicKeyToken=null
// MVID: 7BEBB796-D765-47D7-AFD1-D31EAC2170CD
// Assembly location: D:\Games\Sword of the Stars II Enhanced Edition\bin\x86\sots2_managed.dll

using Kerberos.Sots.Data.ShipFramework;
using Kerberos.Sots.Engine;

namespace Kerberos.Sots.ShipFramework
{
	[GameObjectType(InteropGameObjectType.IGOT_PSIONIC)]
	internal class Psionic : GameObject
	{
		private bool _isActive;
		private bool _isShutDown;
		private float _percentConsumed;

		public SectionEnumerations.PsionicAbility Type { get; set; }

		public bool IsActive
		{
			get
			{
				return this._isActive;
			}
		}

		public void Activate()
		{
			if (this._isActive || this._isShutDown)
				return;
			this.PostSetProp("ActivatePsionic");
		}

		public void Deactivate()
		{
			if (!this._isActive)
				return;
			this.PostSetProp("ReleasePsionic");
		}

		/// <summary>
		/// Lets go of a power that goes off on the release. Deactivate can't do that, because it isn't active until then.
		/// </summary>
		public void Release()
		{
			if (this._isActive || this._isShutDown)
				return;
			this.PostSetProp("ReleasePsionic");
		}

		/// <summary>
		/// Ends the power without using it. Releasing Movement only makes the engine wait for a destination, so its bubble stays; this removes it.
		/// </summary>
		public void Cancel()
		{
			if (!this._isActive)
				return;
			this.PostSetProp("CancelPsionic");
		}

		/// <summary>
		/// Call when the ship using this dies or the battle ends. Ends the power if it's being held, and stops it being used again.
		/// </summary>
		public void ShutDown()
		{
			if (this._isShutDown)
				return;
			this._isShutDown = true;
			this.Cancel();
		}

		public float PercentConsumed
		{
			get
			{
				return this._percentConsumed;
			}
		}

		public override bool OnEngineMessage(InteropMessageID messageId, ScriptMessageReader message)
		{
			if (messageId == InteropMessageID.IMID_SCRIPT_OBJECT_SETPROP)
			{
				string str = message.ReadString();
				if (str == "Update")
				{
					this._percentConsumed = message.ReadSingle();
					return true;
				}
				if (str == "IsActive")
				{
					this._isActive = message.ReadBool();
					// The ship can die between asking for a power and the engine starting it.
					if (this._isShutDown)
						this.Cancel();
					return true;
				}
			}
			return false;
		}
	}
}
