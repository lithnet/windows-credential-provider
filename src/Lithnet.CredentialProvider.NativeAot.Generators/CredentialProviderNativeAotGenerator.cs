using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Lithnet.CredentialProvider.NativeAot.Generators
{
    [Generator(LanguageNames.CSharp)]
    public sealed class CredentialProviderNativeAotGenerator : IIncrementalGenerator
    {
        private const string CredentialProviderBaseTypeName = "global::Lithnet.CredentialProvider.CredentialProviderBase";
        private const string GuidAttributeTypeName = "global::System.Runtime.InteropServices.GuidAttribute";

        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValueProvider<bool> publishAot = context.AnalyzerConfigOptionsProvider.Select(
                static (options, cancellationToken) => IsPublishAotEnabled(options));

            IncrementalValuesProvider<INamedTypeSymbol> providerSymbols = context.SyntaxProvider.CreateSyntaxProvider(
                    static (node, cancellationToken) => node is ClassDeclarationSyntax declaration && declaration.BaseList != null,
                    static (syntaxContext, cancellationToken) => GetCredentialProviderSymbol(syntaxContext))
                .Where(static symbol => symbol != null);

            context.RegisterSourceOutput(
                publishAot.Combine(providerSymbols.Collect()),
                static (productionContext, input) => Generate(productionContext, input.Left, input.Right));
        }

        private static bool IsPublishAotEnabled(AnalyzerConfigOptionsProvider optionsProvider)
        {
            if (!optionsProvider.GlobalOptions.TryGetValue("build_property.PublishAot", out string value))
            {
                return false;
            }

            return bool.TryParse(value, out bool enabled) && enabled;
        }

        private static INamedTypeSymbol GetCredentialProviderSymbol(GeneratorSyntaxContext context)
        {
            ClassDeclarationSyntax declaration = (ClassDeclarationSyntax)context.Node;
            INamedTypeSymbol symbol = context.SemanticModel.GetDeclaredSymbol(declaration) as INamedTypeSymbol;

            if (symbol == null || !IsCredentialProvider(symbol))
            {
                return null;
            }

            return symbol;
        }

        private static bool IsCredentialProvider(INamedTypeSymbol symbol)
        {
            INamedTypeSymbol current = symbol.BaseType;

            while (current != null)
            {
                if (current.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) == CredentialProviderBaseTypeName)
                {
                    return true;
                }

                current = current.BaseType;
            }

            return false;
        }

        private static void Generate(SourceProductionContext context, bool publishAot, ImmutableArray<INamedTypeSymbol> discoveredSymbols)
        {
            if (!publishAot)
            {
                return;
            }

            HashSet<INamedTypeSymbol> uniqueSymbols = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
            List<INamedTypeSymbol> symbols = new List<INamedTypeSymbol>();

            foreach (INamedTypeSymbol symbol in discoveredSymbols)
            {
                if (symbol != null && uniqueSymbols.Add(symbol))
                {
                    symbols.Add(symbol);
                }
            }

            symbols.Sort(static (left, right) => string.CompareOrdinal(
                left.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                right.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)));

            List<ProviderModel> providers = new List<ProviderModel>();
            Dictionary<string, ProviderModel> providersById = new Dictionary<string, ProviderModel>(StringComparer.OrdinalIgnoreCase);
            bool hasConcreteProvider = false;

            foreach (INamedTypeSymbol symbol in symbols)
            {
                if (symbol.IsAbstract)
                {
                    continue;
                }

                hasConcreteProvider = true;

                Location location = GetLocation(symbol);
                string displayName = symbol.ToDisplayString();

                if (IsGeneric(symbol))
                {
                    context.ReportDiagnostic(Diagnostic.Create(GeneratorDiagnosticDescriptors.GenericProvider, location, displayName));
                    continue;
                }

                if (!IsAccessible(symbol))
                {
                    context.ReportDiagnostic(Diagnostic.Create(GeneratorDiagnosticDescriptors.InaccessibleProvider, location, displayName));
                    continue;
                }

                AttributeData guidAttribute = GetGuidAttribute(symbol);
                if (guidAttribute == null)
                {
                    context.ReportDiagnostic(Diagnostic.Create(GeneratorDiagnosticDescriptors.MissingGuid, location, displayName));
                    continue;
                }

                string guidValue = GetGuidValue(guidAttribute);
                if (!Guid.TryParse(guidValue, out Guid providerId))
                {
                    context.ReportDiagnostic(Diagnostic.Create(GeneratorDiagnosticDescriptors.InvalidGuid, location, displayName, guidValue ?? string.Empty));
                    continue;
                }

                if (!HasPublicParameterlessConstructor(symbol))
                {
                    context.ReportDiagnostic(Diagnostic.Create(GeneratorDiagnosticDescriptors.MissingConstructor, location, displayName));
                    continue;
                }

                ProviderModel provider = new ProviderModel(symbol, providerId.ToString("D"));
                if (providersById.TryGetValue(provider.ProviderId, out ProviderModel existingProvider))
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        GeneratorDiagnosticDescriptors.DuplicateGuid,
                        location,
                        displayName,
                        provider.ProviderId,
                        existingProvider.Symbol.ToDisplayString()));
                    continue;
                }

                providersById.Add(provider.ProviderId, provider);
                providers.Add(provider);
            }

            if (providers.Count > 0)
            {
                context.AddSource("CredentialProviderNativeExports.g.cs", NativeExportSourceEmitter.Emit(providers));
            }
            else if (!hasConcreteProvider)
            {
                context.ReportDiagnostic(Diagnostic.Create(GeneratorDiagnosticDescriptors.MissingProvider, Location.None));
            }
        }

        private static AttributeData GetGuidAttribute(INamedTypeSymbol symbol)
        {
            foreach (AttributeData attribute in symbol.GetAttributes())
            {
                if (attribute.AttributeClass != null &&
                    attribute.AttributeClass.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) == GuidAttributeTypeName)
                {
                    return attribute;
                }
            }

            return null;
        }

        private static string GetGuidValue(AttributeData attribute)
        {
            if (attribute.ConstructorArguments.Length != 1)
            {
                return null;
            }

            return attribute.ConstructorArguments[0].Value as string;
        }

        private static bool HasPublicParameterlessConstructor(INamedTypeSymbol symbol)
        {
            foreach (IMethodSymbol constructor in symbol.InstanceConstructors)
            {
                if (constructor.Parameters.Length == 0 && constructor.DeclaredAccessibility == Accessibility.Public)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsAccessible(INamedTypeSymbol symbol)
        {
            INamedTypeSymbol current = symbol;

            while (current != null)
            {
                if (!IsAssemblyAccessible(current.DeclaredAccessibility))
                {
                    return false;
                }

                current = current.ContainingType;
            }

            return true;
        }

        private static bool IsAssemblyAccessible(Accessibility accessibility)
        {
            return accessibility == Accessibility.Public ||
                accessibility == Accessibility.Internal ||
                accessibility == Accessibility.ProtectedOrInternal;
        }

        private static bool IsGeneric(INamedTypeSymbol symbol)
        {
            INamedTypeSymbol current = symbol;

            while (current != null)
            {
                if (current.Arity != 0)
                {
                    return true;
                }

                current = current.ContainingType;
            }

            return false;
        }

        private static Location GetLocation(INamedTypeSymbol symbol)
        {
            foreach (Location location in symbol.Locations)
            {
                if (location.IsInSource)
                {
                    return location;
                }
            }

            return Location.None;
        }
    }
}