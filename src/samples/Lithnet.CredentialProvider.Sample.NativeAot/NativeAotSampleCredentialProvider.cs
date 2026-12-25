using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.Samples.NativeAot
{
    [Guid("C83F9DA5-F92E-4B97-87A9-833D49A7CAB8")]
    public sealed class NativeAotSampleCredentialProvider : CredentialProviderBase
    {
        public override bool IsUsageScenarioSupported(UsageScenario cpus, CredUIWinFlags dwFlags)
        {
            return cpus == UsageScenario.CredUI;
        }

        public override IEnumerable<ControlBase> GetControls(UsageScenario cpus)
        {
            yield return new UserTileControl("image", "NativeAOT image", CreateTransparentImage());
            yield return new LargeLabelControl("status", "NativeAOT credential provider");
            yield return new TextboxControl("email", "Email address");
            yield return new CommandLinkControl("reload", "Reload tiles")
            {
                OnClick = this.ReloadUserTiles
            };
        }

        private static Bitmap CreateTransparentImage()
        {
            var bitmap = new Bitmap(128, 128, PixelFormat.Format32bppArgb);

            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (var brush = new SolidBrush(Color.FromArgb(220, 42, 122, 189)))
            {
                graphics.Clear(Color.Transparent);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.FillEllipse(brush, 12, 12, 104, 104);
            }

            return bitmap;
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
            return new NativeAotSampleCredentialTile(this);
        }

        public override CredentialTile2 CreateUserTile(CredentialProviderUser user)
        {
            return new NativeAotSampleCredentialTile(this);
        }
    }
}