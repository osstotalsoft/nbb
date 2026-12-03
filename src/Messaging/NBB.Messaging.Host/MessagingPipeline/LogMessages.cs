// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using Microsoft.Extensions.Logging;
using System;

namespace NBB.Messaging.Host
{
    /// <summary>
    /// Source-generated log messages for the per-message code paths.
    /// </summary>
    internal static partial class LogMessages
    {
        [LoggerMessage(Level = LogLevel.Information, Message = "Message of type {EventType} processed in {ElapsedMilliseconds} ms.")]
        public static partial void MessageProcessed(this ILogger logger, string eventType, long elapsedMilliseconds);

        [LoggerMessage(Level = LogLevel.Error, Message = "An unhandled exception has occurred while processing message of type {MessageType}.")]
        public static partial void MessageProcessingFailed(this ILogger logger, Exception exception, string messageType);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Message of type {MessageType} could not be processed due to OutOfOrderMessageException. Retry count is {RetryCount}.")]
        public static partial void OutOfOrderMessageRetry(this ILogger logger, string messageType, int retryCount);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Message of type {MessageType} could not be processed due to concurrency exception. The system will automatically retry it.")]
        public static partial void ConcurrencyExceptionRetry(this ILogger logger, string messageType);
    }
}
