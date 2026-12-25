using System.Drawing;
using System.Drawing.Imaging;

namespace Lithnet.CredentialProvider.Samples.NativeAot
{
    public sealed class NativeAotSampleCredentialTile : CredentialTile3
    {
        public NativeAotSampleCredentialTile(CredentialProviderBase credentialProvider)
            : base(credentialProvider)
        {
        }

        protected override void OnSelected()
        {
            this.BeginBulkFieldUpdate();

            try
            {
                this.Controls.GetControl<LargeLabelControl>("status").State = FieldState.DisplayInBoth;
                this.Controls.GetControl<TextboxControl>("email").Options = FieldOptions.Email;
                this.Controls.GetControl<UserTileControl>("image").Bitmap = CreateUpdatedTransparentImage();
            }
            finally
            {
                this.EndBulkFieldUpdate();
            }
        }

        protected override CredentialResponseBase GetCredentials()
        {
            return null;
        }

        private static Bitmap CreateUpdatedTransparentImage()
        {
            var bitmap = new Bitmap(2, 2, PixelFormat.Format32bppArgb);
            bitmap.SetPixel(0, 0, Color.Transparent);
            bitmap.SetPixel(1, 0, Color.Red);
            return bitmap;
        }
    }
}
