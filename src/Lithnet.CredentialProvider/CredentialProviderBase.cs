using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider
{
    /// <summary>
    /// This class represents the base of a credential provider. Inherit from this class to create a new credential provider.
    /// </summary>
    public abstract partial class CredentialProviderBase
    {
        private readonly ICredentialProviderLogger logger;
        private ICredentialProviderEvents CredentialProviderEvents;
        private ICredentialProviderUserArray credentialProviderUsers;

        private IntPtr credentialProviderEventsAdviseContext;
        private bool notifyOnTileCollectionChange;
        private List<CredentialTile> tiles;

        private readonly object inboundSerializationLock = new object();
        private IntPtr inboundSerializationBuffer;
        private int inboundSerializationBufferSize;

        internal ICredentialProviderLoggerFactory LoggerFactory { get; }

        /// <summary>
        /// Gets the GUID of the credential provider
        /// </summary>
        public Guid CredentialProviderId { get; private set; }

        /// <summary>
        /// Gets the list of users that were supplied to the credential provider from LogonUI
        /// </summary>
        public IReadOnlyList<CredentialProviderUser> SuppliedUsers { get; private set; }

        /// <summary>
        /// Gets the usage scenario communicated by LogonUI or CreDUI
        /// </summary>
        public UsageScenario UsageScenario { get; private set; }

        /// <summary>
        /// Gets the flags provided by CredUI
        /// </summary>
        public CredUIWinFlags CredUIFlags { get; private set; }

        /// <summary>
        /// Gets the list of controls used by this credential provider
        /// </summary>
        public ControlCollection Controls { get; private set; }

        /// <summary>
        /// Gets a list of the tiles created for this credential provider
        /// </summary>
        public IReadOnlyList<CredentialTile> Tiles { get; private set; }

        /// <summary>
        /// Gets a value that indicates if this credential provider is loaded by Logon UI
        /// </summary>
        public bool IsLogonUI => this.UsageScenario == UsageScenario.Logon;

        /// <summary>
        /// Gets a value that indicates if the credential provider is loaded by Consent UI (eg UAC prompt)
        /// </summary>
        public bool IsConsentUI => this.UsageScenario == UsageScenario.CredUI && ConsentUIData.IsConsentUIParent();

        /// <summary>
        /// Provides access to the serialized input data provided by CredUI
        /// </summary>
        /// <remarks>
        /// The serialized data is copied into memory owned by the credential provider when it is received. <see cref="CredentialSerialization.SerializationData"/> remains valid until the next serialization is received, the credential provider is unadvised after <see cref="OnUnload"/> returns, or the credential provider is released, at which point the memory is zeroed and freed. Copy the data if it is needed beyond that point.
        /// </remarks>
        public CredentialSerialization InboundSerialization { get; private set; }

        /// <summary>
        /// Initializes a credential provider and obtains its identifier from the <see cref="GuidAttribute"/> on the derived class.
        /// </summary>
        /// <exception cref="InvalidOperationException">The derived credential provider class does not have a <see cref="GuidAttribute"/>.</exception>
        protected CredentialProviderBase()
        {
            this.LoggerFactory = this.GetLoggerFactory();


            this.logger = this.LoggerFactory.CreateLogger(this.GetType());
            var guidAttribute = (GuidAttribute)(this.GetType().GetCustomAttribute(typeof(GuidAttribute)));

            if (guidAttribute == null)
            {
                throw new InvalidOperationException("The Credential Provider must have a [Guid(\"xxx\")] attribute assigned to its class");
            }

            this.CredentialProviderId = Guid.Parse(guidAttribute.Value);
        }

        /// <summary>
        /// Gets a logger factory. Override this method and provide an implementation of <see cref="ICredentialProviderLoggerFactory"/> to enable credential provider logging.
        /// </summary>
        /// <returns>An <see cref="ICredentialProviderLoggerFactory"/> instance.</returns>
        protected virtual ICredentialProviderLoggerFactory GetLoggerFactory() { return TraceLoggerFactory.Instance; }

        /// <summary>
        /// Gets a value indicating whether the credential provider supports the <see cref="UsageScenario"/> provided by LogonUI or CredUI.
        /// </summary>
        /// <param name="cpus">The usage scenario</param>
        /// <param name="dwFlags">Additional flags provided by CredUI</param>
        /// <returns>True, if the credential provider can handle the specified usage scenario, or false if it cannot</returns>
        public abstract bool IsUsageScenarioSupported(UsageScenario cpus, CredUIWinFlags dwFlags);

        /// <summary>
        /// Gets the set of controls used by this provider to render the UI
        /// </summary>
        /// <param name="cpus">The usage scenario to obtain the controls for</param>
        /// <returns>A collection of ControlBase objects</returns>
        public abstract IEnumerable<ControlBase> GetControls(UsageScenario cpus);

        /// <summary>
        /// Gets a value that indicates if the specified user should have a tile rendered for them by this UI
        /// </summary>
        /// <param name="user">Details of the user provided by LogonUI or CredUI</param>
        /// <returns>A value indicating if this credential provider should show a tile for this user</returns>
        public abstract bool ShouldIncludeUserTile(CredentialProviderUser user);

        /// <summary>
        /// Gets a value that indicates if the credential provider should show a generic tile. That is, a tile that is not associated with a specific user.
        /// </summary>
        public abstract bool ShouldIncludeGenericTile();

        /// <summary>
        /// Gets or sets the tile that the credential provider reports as the default credential.
        /// </summary>
        protected internal CredentialTile DefaultTile { get; set; }

        /// <summary>
        /// Gets or sets a value that indicates whether Logon UI or Credential UI should immediately request serialization from the default tile.
        /// </summary>
        protected internal bool DefaultTileAutoLogon { get; set; }

        /// <summary>
        /// Sets the default tile, configures its automatic logon request, and notifies the credential UI to enumerate the tiles again.
        /// </summary>
        /// <param name="tile">A tile in the current <see cref="Tiles"/> collection.</param>
        /// <param name="autoLogon"><see langword="true"/> to make Logon UI or Credential UI immediately request serialization from the default tile; otherwise, <see langword="false"/>.</param>
        /// <exception cref="InvalidOperationException"><paramref name="tile"/> is not in the current <see cref="Tiles"/> collection.</exception>
        public void SetDefaultTile(CredentialTile tile, bool autoLogon)
        {
            if (this.DefaultTile == tile && this.DefaultTileAutoLogon == autoLogon)
            {
                return;
            }

            if (!this.Tiles.Contains(tile))
            {
                throw new InvalidOperationException("The default tile must be one of the tiles provided by the credential provider");
            }

            this.DefaultTile = tile;
            this.DefaultTileAutoLogon = autoLogon;
            this.ReloadUserTiles();
        }

        /// <summary>
        /// Notifies LogonUI that one of more of the tile items has been modified, and should be reloaded
        /// </summary>
        public void ReloadUserTiles()
        {
            this.NotifyHostOfTileCollectionChange();
        }

        /// <summary>
        /// Adds additional user tiles to the collection, and notifies LogonUI that new tiles are available
        /// </summary>
        /// <param name="tiles">One or more credential tiles to add</param>
        public void AddAdditionalUserTiles(params CredentialTile[] tiles)
        {
            if (tiles == null)
            {
                return;
            }

            foreach (var tile in tiles)
            {
                if (!this.tiles.Contains(tile))
                {
                    this.tiles.Add(tile);
                    tile.Initialize();
                }
            }

            this.NotifyHostOfTileCollectionChange();
        }

        /// <summary>
        /// Removes one or more user tiles, and notifies LogonUI that tiles have been removed
        /// </summary>
        /// <param name="tiles">The credential tiles to remove</param>
        public void RemoveUserTiles(params CredentialTile[] tiles)
        {
            if (tiles == null)
            {
                return;
            }

            foreach (var tile in tiles)
            {
                this.tiles.Remove(tile);
            }

            this.NotifyHostOfTileCollectionChange();
        }

        /// <summary>
        /// Creates the generic tile for this credential provider. This method is called when <see cref="ShouldIncludeGenericTile"/> returns <see langword="true"/>.
        /// </summary>
        public abstract CredentialTile CreateGenericTile();

        /// <summary>
        /// Creates a credential tile for the specified user
        /// </summary>
        /// <param name="user">The user to create the tile for</param>
        public abstract CredentialTile2 CreateUserTile(CredentialProviderUser user);

        /// <summary>
        /// This method is called when the LogonUI or CredUI provides inbound credential data. Override this method to respond to the incoming data.
        /// </summary>
        /// <param name="inboundSerialization">The inbound serialized credential </param>
        /// <remarks>
        /// The serialization data refers to memory owned by the credential provider, with the same lifetime as <see cref="InboundSerialization"/>.
        /// </remarks>
        public virtual void OnSetSerialization(CredentialSerialization inboundSerialization) { }

        /// <summary>
        /// This method is first called when the credential provider is initialized. Override this method to perform any initialization tasks
        /// </summary>
        public virtual void OnLoad() { }

        /// <summary>
        /// The method is called when the credential provider is being unloaded. Override this method to perform any cleanup tasks
        /// </summary>
        public virtual void OnUnload() { }

        /// <summary>
        /// Zeroes and frees the inbound serialization copy when the credential provider is released.
        /// </summary>
        ~CredentialProviderBase()
        {
            lock (this.inboundSerializationLock)
            {
                this.ReleaseInboundSerializationBuffer();
            }
        }

        private CredentialSerialization StoreInboundSerialization(CredentialSerialization source)
        {
            int size = (int)source.SerializationSize;
            IntPtr buffer = IntPtr.Zero;

            if (size > 0)
            {
                buffer = Marshal.AllocCoTaskMem(size);

                unsafe
                {
                    Buffer.MemoryCopy(source.SerializationData.ToPointer(), buffer.ToPointer(), size, size);
                }
            }

            var copy = new CredentialSerialization
            {
                AuthenticationPackage = source.AuthenticationPackage,
                ProviderClassGuid = source.ProviderClassGuid,
                SerializationSize = (uint)size,
                SerializationData = buffer
            };

            lock (this.inboundSerializationLock)
            {
                this.ReleaseInboundSerializationBuffer();
                this.inboundSerializationBuffer = buffer;
                this.inboundSerializationBufferSize = size;
                this.InboundSerialization = copy;
            }

            return copy;
        }

        private void ClearInboundSerialization()
        {
            lock (this.inboundSerializationLock)
            {
                this.ReleaseInboundSerializationBuffer();
                this.InboundSerialization = default(CredentialSerialization);
            }
        }

        private void ReleaseInboundSerializationBuffer()
        {
            if (this.inboundSerializationBuffer != IntPtr.Zero)
            {
                PInvoke.SecureZeroMemory(this.inboundSerializationBuffer, (uint)this.inboundSerializationBufferSize);
                Marshal.FreeCoTaskMem(this.inboundSerializationBuffer);
                this.inboundSerializationBuffer = IntPtr.Zero;
                this.inboundSerializationBufferSize = 0;
            }
        }

        private void BuildControls()
        {
            if (this.Controls == null)
            {
                this.Controls = new ControlCollection();

                foreach (var control in this.GetControls(this.UsageScenario))
                {
                    control.SetLogger(this.LoggerFactory);
                    this.Controls.Add(control);
                }

                this.Controls.Lock();
            }
        }

        private List<CredentialTile> GenerateSuppliedUserTiles()
        {
            this.BuildControls();

            var tiles = new List<CredentialTile>();

            var users = new List<CredentialProviderUser>();

            this.credentialProviderUsers.GetCount(out var count);

            for (uint i = 0; i < count; i++)
            {
                var result = this.credentialProviderUsers.GetAt(i, out var user);
                if (result != HRESULT.S_OK)
                {
                    this.logger.LogError($"Could not get user at index {i}");
                    continue;
                }

                user.GetSid(out var sid);

                this.logger.LogTrace($"Got supplied user {i}: with name {user.GetQualifiedUserName()} and SID {sid}");

                var credentialProviderUser = new CredentialProviderUser(this.LoggerFactory, user);
                users.Add(credentialProviderUser);

                try
                {
                    if (this.ShouldIncludeUserTile(credentialProviderUser))
                    {
                        var userTile = this.CreateUserTile(credentialProviderUser);
                        if (userTile != null)
                        {
                            tiles.Add(userTile);
                            userTile.Initialize();
                        }
                    }
                }
                catch (NotImplementedException)
                {
                }
            }

            try
            {
                if (this.ShouldIncludeGenericTile())
                {
                    var genericTile = this.CreateGenericTile();
                    if (genericTile != null)
                    {
                        tiles.Add(genericTile);
                        genericTile.Initialize();
                    }
                }
            }
            catch (NotImplementedException)
            {
            }

            this.SuppliedUsers = users.AsReadOnly();

            return tiles;
        }

        private void SetupTiles()
        {
            this.tiles = new List<CredentialTile>(this.GenerateSuppliedUserTiles());
            this.Tiles = this.tiles.AsReadOnly();
        }

        private void NotifyHostOfTileCollectionChange()
        {
            if (this.notifyOnTileCollectionChange)
            {
                this.CredentialProviderEvents?.CredentialsChanged(this.credentialProviderEventsAdviseContext);
            }
        }
    }
}
