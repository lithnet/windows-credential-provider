using Microsoft.CodeAnalysis;

namespace Lithnet.CredentialProvider.NativeAot.Generators
{
    internal sealed class ProviderModel
    {
        public ProviderModel(INamedTypeSymbol symbol, string providerId)
        {
            this.Symbol = symbol;
            this.ProviderId = providerId;
            this.TypeName = symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }

        public INamedTypeSymbol Symbol { get; }

        public string ProviderId { get; }

        public string TypeName { get; }
    }
}