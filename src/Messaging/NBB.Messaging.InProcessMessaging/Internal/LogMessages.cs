// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using Microsoft.Extensions.Logging;
using System;

namespace NBB.Messaging.InProcessMessaging.Internal
{
    /// <summary>
    /// Source-generated log messages for the per-message code paths.
    /// </summary>
    internal static partial class LogMessages
    {
        [LoggerMessage(Level = LogLevel.Error, Message = "InProcessMessagingTopicSubscriber encountered an error when handling a message from topic {TopicName}.")]
        public static partial void MessageHandlingFailed(this ILogger logger, Exception exception, string topicName);

        [LoggerMessage(Level = LogLevel.Debug, Message = "InProcess message published to topic {Topic} in {ElapsedMilliseconds} ms")]
        public static partial void MessagePublished(this ILogger logger, string topic, long elapsedMilliseconds);
    }
}
