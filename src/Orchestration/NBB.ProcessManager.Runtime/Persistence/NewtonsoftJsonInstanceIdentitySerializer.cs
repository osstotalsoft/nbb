// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using Newtonsoft.Json;

namespace NBB.ProcessManager.Runtime.Persistence
{
    /// <summary>
    /// Serializes instance identities with Newtonsoft.Json, as older NBB versions do. It is the default,
    /// and keeps the stream ids of the instances they started.
    /// </summary>
    public class NewtonsoftJsonInstanceIdentitySerializer : IInstanceIdentitySerializer
    {
        public static NewtonsoftJsonInstanceIdentitySerializer Default { get; } = new();

        public string Serialize(object identity) => JsonConvert.SerializeObject(identity);
    }
}
