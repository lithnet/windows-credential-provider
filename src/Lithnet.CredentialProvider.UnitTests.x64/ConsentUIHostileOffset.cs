namespace Lithnet.CredentialProvider.UnitTests
{
    /// <summary>
    /// Identifies a malformed string offset written into a test ConsentUI data structure.
    /// </summary>
    public enum ConsentUIHostileOffset
    {
        EqualToSize,
        BeyondSize,
        InsideHeader,
        InsideTypeSpecificStructure,
        Negative,
        MaximumValue
    }
}
