using Microsoft.CodeAnalysis;

namespace Lithnet.CredentialProvider.NativeAot.Generators
{
    internal static class GeneratorDiagnosticDescriptors
    {
        private const string Category = "Lithnet.CredentialProvider.NativeAot";

        public static readonly DiagnosticDescriptor MissingGuid = new DiagnosticDescriptor(
            "LCPNA001",
            "Credential provider GUID is required",
            "Credential provider '{0}' must declare System.Runtime.InteropServices.GuidAttribute when PublishAot is true",
            Category,
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor InvalidGuid = new DiagnosticDescriptor(
            "LCPNA002",
            "Credential provider GUID is invalid",
            "Credential provider '{0}' has invalid GuidAttribute value '{1}'",
            Category,
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor GenericProvider = new DiagnosticDescriptor(
            "LCPNA003",
            "Generic credential providers are not supported",
            "Credential provider '{0}' must be a non-generic type when PublishAot is true",
            Category,
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor MissingConstructor = new DiagnosticDescriptor(
            "LCPNA004",
            "Public parameterless constructor is required",
            "Credential provider '{0}' must have a public parameterless constructor when PublishAot is true",
            Category,
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor InaccessibleProvider = new DiagnosticDescriptor(
            "LCPNA005",
            "Credential provider type is inaccessible",
            "Credential provider '{0}' and its containing types must be public or internal when PublishAot is true",
            Category,
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor DuplicateGuid = new DiagnosticDescriptor(
            "LCPNA006",
            "Credential provider GUID is duplicated",
            "Credential provider '{0}' uses GUID '{1}', which is already used by '{2}'",
            Category,
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor MissingProvider = new DiagnosticDescriptor(
            "LCPNA007",
            "Concrete credential provider is required",
            "The project must declare at least one concrete CredentialProviderBase type when PublishAot is true",
            Category,
            DiagnosticSeverity.Error,
            true);
    }
}