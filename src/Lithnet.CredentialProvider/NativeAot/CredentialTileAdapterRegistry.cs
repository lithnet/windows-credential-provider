using System;
using System.Runtime.CompilerServices;

namespace Lithnet.CredentialProvider.NativeAot
{
    internal sealed class CredentialTileAdapterRegistry
    {
        private readonly ConditionalWeakTable<CredentialTile, ICredentialTileAdapter> adapters = new ConditionalWeakTable<CredentialTile, ICredentialTileAdapter>();

        internal ICredentialTileAdapter GetOrCreate(CredentialTile tile)
        {
            if (tile == null)
            {
                throw new ArgumentNullException(nameof(tile));
            }

            return this.adapters.GetValue(tile, CreateAdapter);
        }

        private static ICredentialTileAdapter CreateAdapter(CredentialTile tile)
        {
            if (tile is CredentialTile3 tile3)
            {
                return new CredentialTile3Adapter(tile3);
            }

            if (tile is CredentialTile2 tile2)
            {
                return new CredentialTile2Adapter(tile2);
            }

            return new CredentialTileAdapter(tile);
        }
    }
}