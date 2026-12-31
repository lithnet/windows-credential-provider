using System;
using System.Runtime.InteropServices;
using System.Security;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider
{
    /// <summary>
    /// A masked password text box, with a Password property that provides the password as a secure string
    /// </summary>
    public class SecurePasswordTextboxControl : ControlBase
    {
        private SecureString password;

        /// <summary>
        /// Creates a new <see cref="SecurePasswordTextboxControl"/> control.
        /// </summary>
        /// <param name="key">The unique key for this control</param>
        public SecurePasswordTextboxControl(string key) : this(key, null) { }

        /// <summary>
        /// Creates a new <see cref="SecurePasswordTextboxControl"/> control.
        /// </summary>
        /// <param name="key">The unique key for this control</param>
        /// <param name="label">The label associated with the control</param>
        public SecurePasswordTextboxControl(string key, string label) : base(key, label, FieldType.PasswordText) { }

        /// <summary>
        /// Gets or sets the password value as a secure string
        /// </summary>
        public SecureString Password
        {
            get { return this.password; }
            set
            {
                if (this.password != value)
                {
                    this.password = value;
                    using (SecureString snapshot = value?.Copy())
                    {
                        if (snapshot?.Length > 0)
                        {
                            var byteCount = (uint)((snapshot.Length + 1) * sizeof(char));
                            var ptr = Marshal.SecureStringToCoTaskMemUnicode(snapshot);

                            try
                            {
                                this.logger.LogWarningDebug($"0x:{ptr.ToString("X16")} - CONTROL: Created ptr for outgoing SetFieldString");
                                this.Events?.SetFieldString(this.Credential, this.Id, ptr);
                            }
                            finally
                            {
                                PInvoke.SecureZeroMemory(ptr, byteCount);
                                Marshal.FreeCoTaskMem(ptr);
                            }
                        }
                        else
                        {
                            this.Events?.SetFieldString(this.Credential, this.Id, IntPtr.Zero);
                        }
                    }

                    this.RaisePropertyChanged(nameof(this.Password));
                }
            }
        }

        internal void SetPasswordInternal(SecureString s)
        {
            this.password = s;
            this.RaisePropertyChanged(nameof(this.Password));
        }

        private SecurePasswordTextboxControl(SecurePasswordTextboxControl source) : base(source) { }

        internal override ControlBase Clone()
        {
            var clone = new SecurePasswordTextboxControl(this);
            clone.password = this.password;
            return clone;
        }
    }
}
