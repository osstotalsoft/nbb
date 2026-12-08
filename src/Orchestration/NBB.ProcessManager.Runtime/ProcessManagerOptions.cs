// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using NBB.ProcessManager.Runtime.Persistence;

namespace NBB.ProcessManager.Runtime
{
    /// <summary>
    /// Options of the process manager runtime, set when calling AddProcessManager.
    /// </summary>
    public class ProcessManagerOptions
    {
        /// <summary>
        /// Backward compatibility flag, true by default: the identity part of instance stream ids is serialized with
        /// Newtonsoft.Json (<see cref="NewtonsoftJsonInstanceIdentitySerializer"/>), as in older NBB versions.
        /// Set it to false to use System.Text.Json (<see cref="SystemTextJsonInstanceIdentitySerializer"/>) with its default options.
        /// The two write the same stream ids for Guid, integer and plain ASCII string identities, and different ones
        /// for strings with escaped characters and for decimals and doubles: instances started under such an identity
        /// are not found after switching.
        /// </summary>
        public bool UseBackwardCompatibleInstanceIdentitySerializer { get; set; } = true;
    }
}
