// Decompiled with JetBrains decompiler
// Type: Kerberos.Sots.UI.ConsequenceEditDialog
// Assembly: sots2_managed, Version=2.0.25104.1, Culture=neutral, PublicKeyToken=null
// MVID: 7BEBB796-D765-47D7-AFD1-D31EAC2170CD
// Assembly location: D:\Games\Sword of the Stars II Enhanced Edition\bin\x86\sots2_managed.dll

using Kerberos.Sots.Data;
using Kerberos.Sots.Framework;
using System.Collections.Generic;

namespace Kerberos.Sots.UI
{
	internal class ConsequenceEditDialog : Dialog
	{
		public static Dictionary<ConsequenceType, SpinnerValueDescriptor> ConsequenceTypeSpinnerDescriptors = new Dictionary<ConsequenceType, SpinnerValueDescriptor>()
	{
	  {
		ConsequenceType.DiplomaticPointPenalty,
		new SpinnerValueDescriptor()
		{
		  min = 1.0,
		  max = 100.0,
		  rateOfChange = 1.0
		}
	  },
	  {
		ConsequenceType.Fine,
		new SpinnerValueDescriptor()
		{
		  min = 50000.0,
		  max = 999999999999.0,
		  rateOfChange = 50000.0
		}
	  }
	};
		public const string DoneButton = "btnDone";
		public const string TypeList = "lstType";
		public const string ValueEditBox = "txtValue";
		private TreatyConsequenceInfo _editedConsequence;
		private Vector3 _panelColor;
		private ValueBoundSpinner _valueSpinner;

		public ConsequenceEditDialog(
		  App game,
		  ref TreatyConsequenceInfo tci,
		  Vector3 panelColor,
		  string template = "TreatyConsequencePopup")
		  : base(game, template)
		{
			this._editedConsequence = tci;
			this._panelColor = panelColor;
		}

		public override void Initialize()
		{
			DiplomacyUI.SyncPanelColor(this._app, this.ID, this._panelColor);
			this._app.UI.ClearItems("lstType");
			foreach (KeyValuePair<ConsequenceType, string> consequenceTypeLoc in TreatyEditDialog.ConsequenceTypeLocMap)
				this._app.UI.AddItem("lstType", string.Empty, (int)consequenceTypeLoc.Key, App.Localize(consequenceTypeLoc.Value));
			this._app.UI.SetSelection("lstType", (int)this._editedConsequence.Type);
			this._app.UI.SetPropertyString("txtValue", "text", ((double)this._editedConsequence.ConsequenceValue).ToString("0"));
			float amount = this._editedConsequence.ConsequenceValue;
			this._valueSpinner = new ValueBoundSpinner(this.UI, "spnValue", 0.0, 1.0, 1.0, 1.0);
			this._valueSpinner.ValueChanged += new ValueChangedEventHandler(this._valueSpinner_ValueChanged);
			if (ConsequenceEditDialog.ConsequenceTypeSpinnerDescriptors.ContainsKey(this._editedConsequence.Type))
			{
				this._valueSpinner.SetValueDescriptor(ConsequenceEditDialog.ConsequenceTypeSpinnerDescriptors[this._editedConsequence.Type]);
				this.KeepValue(amount == 0f ? this._valueSpinner.Value : (double)amount);
				this._app.UI.SetPropertyString("txtValue", "text", ((double)this._editedConsequence.ConsequenceValue).ToString("0"));
				this._valueSpinner.SetVisible(true);
				this._app.UI.SetVisible("txtValue", true);
			}
			else
			{
				this._valueSpinner.SetVisible(false);
				this._app.UI.SetVisible("txtValue", false);
			}
		}

		private void _valueSpinner_ValueChanged(object sender, ValueChangedEventArgs e)
		{
			this.KeepValue(e.NewValue);
			this._app.UI.SetText("txtValue", ((double)this._editedConsequence.ConsequenceValue).ToString("0"));
		}

		private void KeepValue(double value)
		{
			SpinnerValueDescriptor limits;
			if (!ConsequenceEditDialog.ConsequenceTypeSpinnerDescriptors.TryGetValue(this._editedConsequence.Type, out limits))
				return;
			// The arrows go in steps of 50,000, but you can type less.
			limits.min = 1.0;
			value = limits.Clamp(value);
			this._editedConsequence.ConsequenceValue = (float)value;
			this._valueSpinner.FollowValue(value);
		}

		protected override void OnPanelMessage(string panelName, string msgType, string[] msgParams)
		{
			if (this._valueSpinner.TryPanelMessage(panelName, msgType, msgParams, PanelBinding.PanelMessageTargetFlags.Self | PanelBinding.PanelMessageTargetFlags.Recursive))
				return;
			if (msgType == "list_sel_changed")
			{
				if (!(panelName == "lstType"))
					return;
				ConsequenceType type = (ConsequenceType)int.Parse(msgParams[0]);
				// Opening the window picks the type too, and that mustn't reset the amount.
				if (type == this._editedConsequence.Type)
					return;
				this._editedConsequence.Type = type;
				if (ConsequenceEditDialog.ConsequenceTypeSpinnerDescriptors.ContainsKey(this._editedConsequence.Type))
				{
					this._valueSpinner.SetValueDescriptor(ConsequenceEditDialog.ConsequenceTypeSpinnerDescriptors[this._editedConsequence.Type]);
					this._editedConsequence.ConsequenceValue = (float)this._valueSpinner.Value;
					this._app.UI.SetPropertyString("txtValue", "text", ((double)this._editedConsequence.ConsequenceValue).ToString("0"));
					this._valueSpinner.SetVisible(true);
					this._app.UI.SetVisible("txtValue", true);
				}
				else
				{
					this._valueSpinner.SetVisible(false);
					this._app.UI.SetVisible("txtValue", false);
				}
			}
			else if (msgType == "button_clicked")
			{
				if (!(panelName == "btnDone"))
					return;
				this._app.UI.CloseDialog((Dialog)this, true);
			}
			else
			{
				if (!(msgType == "text_changed") || panelName != "txtValue")
					return;
				float result = 0.0f;
				if (!float.TryParse(msgParams[0], out result))
					return;
				this.KeepValue((double)result);
				if (result > this._editedConsequence.ConsequenceValue)
					this._app.UI.SetText("txtValue", ((double)this._editedConsequence.ConsequenceValue).ToString("0"));
			}
		}

		public override string[] CloseDialog()
		{
			return new List<string>().ToArray();
		}
	}
}
