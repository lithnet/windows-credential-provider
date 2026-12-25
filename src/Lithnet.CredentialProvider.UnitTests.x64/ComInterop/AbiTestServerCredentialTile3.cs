namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    internal sealed class AbiTestServerCredentialTile3 : CredentialTile3
    {
        public AbiTestServerCredentialTile3(CredentialProviderBase credentialProvider) : base(credentialProvider)
        {
        }

        public int LoadCount { get; private set; }

        public int UnloadCount { get; private set; }

        public int LastReportedStatus { get; private set; }

        public int LastReportedSubstatus { get; private set; }

        public override void OnLoad()
        {
            this.LoadCount++;
        }

        public override void OnUnload()
        {
            this.UnloadCount++;
        }

        protected override NativeSerializationResponse OnGetSerialization()
        {
            return new NativeSerializationResponse
            {
                HResult = CredentialProviderAbi.S_FALSE,
                SerializationResponse = SerializationResponse.ReturnNoCredentialFinished,
                SerializedCredentials = new CredentialSerialization
                {
                    AuthenticationPackage = 0x11223344,
                    ProviderClassGuid = new System.Guid("A07CB080-87E6-44BA-9135-A15985983122"),
                    SerializationSize = 0,
                    SerializationData = System.IntPtr.Zero
                },
                OptionalStatusText = "ABI serialization",
                OptionalStatusIcon = StatusIcon.Warning
            };
        }

        protected override void OnLogonStatusReported(int ntStatusCode, int ntSubstatusCode, out string optionalStatusText, out StatusIcon optionalStatusIcon)
        {
            this.LastReportedStatus = ntStatusCode;
            this.LastReportedSubstatus = ntSubstatusCode;
            optionalStatusText = "ABI report";
            optionalStatusIcon = StatusIcon.Warning;
        }

        protected override CredentialResponseBase GetCredentials()
        {
            return null;
        }
    }
}