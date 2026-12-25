using System;
using System.ComponentModel;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    /// <summary>
    /// Provides the native COM activation entry points used by code generated during a NativeAOT publish.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static unsafe class CredentialProviderComServer
    {
        private const int ClassEClassNotAvailable = unchecked((int)0x80040111);

        internal static readonly Guid IUnknownInterfaceId = new Guid("00000000-0000-0000-C000-000000000046");

        /// <summary>
        /// Creates a class factory when the requested class identifier matches the credential provider type.
        /// </summary>
        /// <typeparam name="TProvider">The credential provider type to activate.</typeparam>
        /// <param name="providerId">The class identifier assigned to <typeparamref name="TProvider"/>.</param>
        /// <param name="classId">A pointer to the class identifier requested by Windows.</param>
        /// <param name="interfaceId">A pointer to the class factory interface identifier requested by Windows.</param>
        /// <param name="result">A pointer that receives the requested class factory interface.</param>
        /// <returns>An HRESULT that reports the activation result.</returns>
        public static int GetClassObject<TProvider>(Guid providerId, IntPtr classId, IntPtr interfaceId, IntPtr result)
            where TProvider : CredentialProviderBase, new()
        {
            if (result == IntPtr.Zero)
            {
                return HRESULT.E_POINTER;
            }

            *(IntPtr*)result = IntPtr.Zero;

            try
            {
                if (classId == IntPtr.Zero || interfaceId == IntPtr.Zero)
                {
                    return HRESULT.E_POINTER;
                }

                Guid requestedClassId = *(Guid*)classId;
                if (requestedClassId != providerId)
                {
                    return ClassEClassNotAvailable;
                }

                Guid requestedInterfaceId = *(Guid*)interfaceId;
                var classFactory = new CredentialProviderClassFactory(static () => new TProvider());
                IntPtr classFactoryInterface = classFactory.GetInterface(requestedInterfaceId);

                if (classFactoryInterface == IntPtr.Zero)
                {
                    return HRESULT.E_NOINTERFACE;
                }

                *(IntPtr*)result = classFactoryInterface;
                return HRESULT.S_OK;
            }
            catch
            {
                return HRESULT.E_FAIL;
            }
        }

        /// <summary>
        /// Reports that the native credential provider server must remain loaded.
        /// </summary>
        /// <returns><c>S_FALSE</c>, which prevents COM from unloading the server while Windows can still use its objects.</returns>
        public static int CanUnloadNow()
        {
            return HRESULT.S_FALSE;
        }
    }
}