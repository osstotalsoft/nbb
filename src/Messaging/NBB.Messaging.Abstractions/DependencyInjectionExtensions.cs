// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using NBB.Messaging.Abstractions;
using System;
using System.Linq;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection
{
    public static class DependencyInjectionExtensions
    {
        public static IServiceCollection AddMessageBus(this IServiceCollection services)
            => services.AddMessageBus(null);

        /// <summary>
        /// Adds the message bus, with the <see cref="MessageBusOptions"/> set by <paramref name="configure"/>.
        /// When the message bus is already added, <paramref name="configure"/> changes the options it was added with.
        /// </summary>
        public static IServiceCollection AddMessageBus(this IServiceCollection services, Action<MessageBusOptions> configure)
        {
            // a second call would register undecorated publisher and subscriber services again
            var addedOptions = services
                .FirstOrDefault(d => d.ServiceType == typeof(MessageBusOptions))?.ImplementationInstance as MessageBusOptions;
            if (addedOptions != null)
            {
                configure?.Invoke(addedOptions);
                return services;
            }

            var options = new MessageBusOptions();
            configure?.Invoke(options);

            services.AddSingleton(options);
            services.AddSingleton<IMessageBusPublisher, MessageBusPublisher>();
            services.AddSingleton<IMessageBusSubscriber, MessageBusSubscriber>();
            services.AddSingleton<ITopicRegistry, DefaultTopicRegistry>();
            services.AddSingleton<IMessageSerDes>(serviceProvider => CreateMessageSerDes(serviceProvider, options));
            services.AddSingleton<IMessageTypeRegistry, DefaultMessageTypeRegistry>();
            services.AddSingleton<IMessageBus, MessageBus>();
            services.AddSingleton<IDeadLetterQueue, DefaultDeadLetterQueue>();

            ApplyDeferredConfigurations(services);

            return services;
        }

        /// <summary>
        /// Configures the message bus services (for example decorates <see cref="IMessageBusPublisher"/>),
        /// regardless of whether <see cref="AddMessageBus"/> has been called yet.
        /// If the message bus is already registered the configuration is applied immediately,
        /// otherwise it is applied when <see cref="AddMessageBus"/> is called.
        /// If the message bus is never registered the configuration is not applied.
        /// A configuration applied by <see cref="AddMessageBus"/> runs before the registrations that follow it,
        /// so its decorators end up inside the decorators added after <see cref="AddMessageBus"/>.
        /// </summary>
        public static IServiceCollection ConfigureMessageBusServices(this IServiceCollection services, Action<IServiceCollection> configure)
        {
            ArgumentNullException.ThrowIfNull(configure);

            if (services.Any(d => d.ServiceType == typeof(IMessageBusPublisher)))
            {
                configure(services);
            }
            else
            {
                services.AddSingleton(new MessageBusServicesConfiguration(configure));
            }

            return services;
        }

        // Read when the serializer is first resolved, so a later AddMessageBus call can still change the flag.
        private static IMessageSerDes CreateMessageSerDes(IServiceProvider serviceProvider, MessageBusOptions options)
        {
            var messageTypeRegistry = serviceProvider.GetRequiredService<IMessageTypeRegistry>();

            return options.UseBackwardCompatibleSerializer
                ? new NewtonsoftJsonMessageSerDes(messageTypeRegistry)
                : new SystemTextJsonMessageSerDes(messageTypeRegistry);
        }

        private static void ApplyDeferredConfigurations(IServiceCollection services)
        {
            var deferred = services
                .Where(d => d.ServiceType == typeof(MessageBusServicesConfiguration))
                .ToList();

            foreach (var descriptor in deferred)
            {
                services.Remove(descriptor);
                ((MessageBusServicesConfiguration)descriptor.ImplementationInstance).Configure(services);
            }
        }
    }
}
