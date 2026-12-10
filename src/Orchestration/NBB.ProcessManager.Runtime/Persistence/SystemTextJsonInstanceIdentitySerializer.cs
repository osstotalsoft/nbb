// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System.Text.Json;

namespace NBB.ProcessManager.Runtime.Persistence
{
    /// <summary>
    /// Serializes instance identities with System.Text.Json and its default options.
    /// </summary>
    /// <remarks>
    /// For Guid, integer and plain ASCII string identities it writes the same text as
    /// <see cref="NewtonsoftJsonInstanceIdentitySerializer"/>. It writes different text for strings it escapes
    /// (non-ASCII characters, <c>+ &lt; &gt; &amp; '</c>) and for decimals and doubles
    /// (<c>10</c> instead of <c>10.0</c>), so instances started with Newtonsoft.Json under such identities
    /// are not found after switching.
    /// </remarks>
    public class SystemTextJsonInstanceIdentitySerializer : IInstanceIdentitySerializer
    {
        public static SystemTextJsonInstanceIdentitySerializer Default { get; } = new();

        // The runtime type: identities arrive as object.
        public string Serialize(object identity) =>
            JsonSerializer.Serialize(identity, identity?.GetType() ?? typeof(object), JsonSerializerOptions.Default);
    }
}
