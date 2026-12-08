// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

namespace NBB.ProcessManager.Runtime.Persistence
{
    /// <summary>
    /// Serializes the identity of a process instance (what the definition's correlation returns) into the last part
    /// of the instance's stream id: <c>{definition type}:{data type}:{serialized identity}</c>.
    /// </summary>
    /// <remarks>
    /// The stream id is how an instance finds its events, so an implementation must keep returning the same text
    /// for the same identity. Replacing it renames the stream of every identity the two implementations serialize
    /// differently, and those instances lose their history.
    /// </remarks>
    public interface IInstanceIdentitySerializer
    {
        string Serialize(object identity);
    }
}
