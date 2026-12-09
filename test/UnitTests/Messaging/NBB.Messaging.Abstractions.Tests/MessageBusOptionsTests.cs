// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace NBB.Messaging.Abstractions.Tests
{
    public class MessageBusOptionsTests
    {
        private static IMessageSerDes ResolveMessageSerDes(IServiceCollection services)
        {
            using var serviceProvider = services.BuildServiceProvider();

            return serviceProvider.GetRequiredService<IMessageSerDes>();
        }

        [Fact]
        public void Should_use_newtonsoft_json_by_default()
        {
            var services = new ServiceCollection();
            services.AddMessageBus();

            ResolveMessageSerDes(services).Should().BeOfType<NewtonsoftJsonMessageSerDes>();
        }

        [Fact]
        public void Should_use_newtonsoft_json_when_the_options_do_not_switch_the_serializer()
        {
            var services = new ServiceCollection();
            services.AddMessageBus(_ => { });

            ResolveMessageSerDes(services).Should().BeOfType<NewtonsoftJsonMessageSerDes>();
        }

        [Fact]
        public void Should_use_system_text_json_when_the_options_switch_the_serializer()
        {
            var services = new ServiceCollection();
            services.AddMessageBus(o => o.UseSystemTextSerializer());

            ResolveMessageSerDes(services).Should().BeOfType<SystemTextJsonMessageSerDes>();
        }

        [Fact]
        public void Should_switch_the_serializer_when_the_message_bus_is_added_again()
        {
            var services = new ServiceCollection();
            services.AddMessageBus();
            services.AddMessageBus(o => o.UseSystemTextSerializer());

            ResolveMessageSerDes(services).Should().BeOfType<SystemTextJsonMessageSerDes>();
        }

        [Fact]
        public void Should_keep_the_serializer_when_the_message_bus_is_added_again_without_options()
        {
            var services = new ServiceCollection();
            services.AddMessageBus(o => o.UseSystemTextSerializer());
            services.AddMessageBus();

            ResolveMessageSerDes(services).Should().BeOfType<SystemTextJsonMessageSerDes>();
        }
    }
}
