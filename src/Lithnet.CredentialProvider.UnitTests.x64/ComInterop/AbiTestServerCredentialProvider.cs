using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    [Guid("A94D25B4-8177-4893-AD28-A83C75587A94")]
    internal sealed class AbiTestServerCredentialProvider : CredentialProviderBase
    {
        public AbiTestServerCredentialProvider()
        {
            this.Field = new SmallLabelControl("message", "COM ABI test");
            this.Textbox = new TextboxControl("textbox", "Text")
            {
                Text = "Initial text",
                Options = FieldOptions.Email
            };
            this.Checkbox = new CheckboxControl("checkbox", "Remember")
            {
                IsChecked = true
            };
            this.Combobox = new ComboboxControl("combobox", "Choice");
            this.Combobox.ComboBoxItems.Add("First");
            this.Combobox.ComboBoxItems.Add("Second");
            this.Combobox.SelectedItemIndex = 1;
            this.CommandLink = new CommandLinkControl("command", "Run command")
            {
                OnClick = () => this.CommandClickCount++
            };
            this.SubmitButton = new SubmitButtonControl("submit", "Submit", this.Textbox);
            this.Logo = new CredentialProviderLogoControl("logo", "Logo");
        }

        public SmallLabelControl Field { get; }

        public TextboxControl Textbox { get; }

        public CheckboxControl Checkbox { get; }

        public ComboboxControl Combobox { get; }

        public CommandLinkControl CommandLink { get; }

        public SubmitButtonControl SubmitButton { get; }

        public CredentialProviderLogoControl Logo { get; }

        public AbiTestServerCredentialTile3 Tile { get; private set; }

        public int CommandClickCount { get; private set; }

        public int LoadCount { get; private set; }

        public int UnloadCount { get; private set; }

        public CredentialSerialization LastInboundSerialization { get; private set; }

        public override bool IsUsageScenarioSupported(UsageScenario cpus, CredUIWinFlags dwFlags)
        {
            return cpus == UsageScenario.CredUI;
        }

        public override IEnumerable<ControlBase> GetControls(UsageScenario cpus)
        {
            return new ControlBase[]
            {
                this.Field,
                this.Textbox,
                this.Checkbox,
                this.Combobox,
                this.CommandLink,
                this.SubmitButton,
                this.Logo
            };
        }

        public override bool ShouldIncludeUserTile(CredentialProviderUser user)
        {
            return false;
        }

        public override bool ShouldIncludeGenericTile()
        {
            return true;
        }

        public override CredentialTile CreateGenericTile()
        {
            this.Tile = new AbiTestServerCredentialTile3(this);
            return this.Tile;
        }

        public override CredentialTile2 CreateUserTile(CredentialProviderUser user)
        {
            return null;
        }

        public override void OnSetSerialization(CredentialSerialization inboundSerialization)
        {
            this.LastInboundSerialization = inboundSerialization;
        }

        public override void OnLoad()
        {
            this.LoadCount++;
        }

        public override void OnUnload()
        {
            this.UnloadCount++;
        }
    }
}