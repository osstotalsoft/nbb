// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using Microsoft.Extensions.Logging;
using System;

namespace NBB.Messaging.Abstractions
{
    /// <summary>
    /// Source-generated log messages for the per-message code paths.
    /// </summary>
    internal static partial class LogMessages
    {
        [LoggerMessage(Level = LogLevel.Debug, Message = "Messaging publisher sent a message for subject {Subject}")]
        public static partial void MessagePublished(this ILogger logger, string subject);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Messaging subscriber received message from subject {Subject}")]
        public static partial void MessageReceived(this ILogger logger, string subject);

        [LoggerMessage(Level = LogLevel.Error, Message = "Messaging subscriber encountered an error when handling a message from subject {Subject}.")]
        public static partial void MessageHandlingFailed(this ILogger logger, Exception exception, string subject);
    }
}
