using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    [Guid("6B0E8F3C-61E2-4F7B-9D84-2E5A0C7B1D43")]
    internal sealed class StringInputTestCredentialProvider : CredentialProviderBase
    {
        public const string TextKey = "text";

        public const string SecurePasswordKey = "securepassword";

        public const string InsecurePasswordKey = "insecurepassword";

        public AbiTestCredentialTile2 Tile { get; private set; }

        public override bool IsUsageScenarioSupported(UsageScenario cpus, CredUIWinFlags dwFlags)
        {
            return cpus == UsageScenario.CredUI;
        }

        public override IEnumerable<ControlBase> GetControls(UsageScenario cpus)
        {
            return new ControlBase[]
            {
                new TextboxControl(TextKey, "Text"),
                new SecurePasswordTextboxControl(SecurePasswordKey, "Secure password"),
                new InsecurePasswordTextboxControl(InsecurePasswordKey, "Insecure password"),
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
            this.Tile = new AbiTestCredentialTile2(this);
            return this.Tile;
        }

        public override CredentialTile2 CreateUserTile(CredentialProviderUser user)
        {
            return null;
        }
    }
}
