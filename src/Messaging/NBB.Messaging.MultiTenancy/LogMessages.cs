// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using Microsoft.Extensions.Logging;
using System;

namespace NBB.Messaging.MultiTenancy
{
    /// <summary>
    /// Source-generated log messages for the per-message code paths.
    /// </summary>
    internal static partial class LogMessages
    {
        [LoggerMessage(Level = LogLevel.Debug, Message = "Tenant could not be identified. Message {Topic} will be ignored.")]
        public static partial void TenantNotIdentified(this ILogger logger, string topic);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Tenant {Tenant} not found or not enabled. Message {Topic} will be ignored.")]
        public static partial void TenantNotFound(this ILogger logger, Guid tenant, string topic);
    }
}
