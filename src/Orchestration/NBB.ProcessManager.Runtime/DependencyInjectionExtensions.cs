// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using NBB.Core.Effects;
using NBB.ProcessManager.Definition.SideEffects;
using NBB.ProcessManager.Runtime.Persistence;
using NBB.ProcessManager.Runtime.SideEffectHandlers;
using NBB.ProcessManager.Runtime.Timeouts;
using System;
using System.Reflection;
using NBB.ProcessManager.Runtime;
using Unit = NBB.Core.Effects.Unit;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection
{
    public static class DependencyInjectionExtensions
    {
        public static IServiceCollection AddProcessManager(this IServiceCollection services, params Assembly[] assemblies)
            => services.AddProcessManager(null, assemblies);

        /// <summary>
        /// Adds the process manager runtime and the definitions found in <paramref name="assemblies"/>,
        /// with the <see cref="ProcessManagerOptions"/> set by <paramref name="configure"/>.
        /// </summary>
        public static IServiceCollection AddProcessManager(this IServiceCollection services,
            Action<ProcessManagerOptions> configure, params Assembly[] assemblies)
        {
            var options = new ProcessManagerOptions();
            configure?.Invoke(options);

            services.AddProcessManagerDefinition(assemblies);
            services.AddScoped<ProcessExecutionCoordinator>();
            services.AddScoped<IInstanceDataRepository, InstanceDataRepository>();
            services.AddSingleton<IInstanceIdentitySerializer>(options.UseBackwardCompatibleInstanceIdentitySerializer
                ? NewtonsoftJsonInstanceIdentitySerializer.Default
                : SystemTextJsonInstanceIdentitySerializer.Default);
            services.AddEffects();
            services.AddTimeoutEffects();
            services.AddMessagingEffects();
            services.AddHttpEffects();

            return services;
        }

        private static void AddTimeoutEffects(this IServiceCollection services)
        {
            services.AddHostedService<TimeoutsService>();
            services.AddSingleton<TimeoutsManager>();
            services.AddSingleton<ITimeoutsRepository, InMemoryTimeoutRepository>();
            services.AddSingleton<Func<DateTime>>(provider => () => DateTime.UtcNow);
            services.AddSingleton<ISideEffectHandler<CancelTimeouts, Unit>, CancelTimeoutsHandler>();
            services.AddSingleton(typeof(IRequestTimeoutHandler<>), typeof(RequestTimeoutHandler<>));
        }
    }
}