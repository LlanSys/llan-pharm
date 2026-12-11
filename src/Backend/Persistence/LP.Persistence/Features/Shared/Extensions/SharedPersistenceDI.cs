using LP.Domain.Shared;
using LP.Persistence.Common.Configuration;
using LP.Persistence.Features.Shared.Migrations.Generators;
using LP.Domain.Features.IAM.Contracts;
using LP.Domain.Shared.Contracts;
using LP.Domain.Shared.Contracts.Common;
using LP.Domain.Features.IAM.Users.Contracts.Repositories;
using LP.Domain.Features.Shared.Payments.Contracts.Repositories;
using LP.Domain.Shared.Contracts.Repositories;
using LP.Persistence.Features.Shared;
using LP.Persistence.Features.Shared.DataContext;
using LP.Persistence.Features.Shared.EmailTemplates.Repositories;
using LP.Persistence.Features.Shared.FailedMessages.Repositories;

using LP.Persistence.Features.Shared.Payments.Repositories;
using LP.Domain.Features.Shared.OrgSettings.Contracts.Repositories;
using LP.Persistence.Features.Shared.OrgSettings.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Reflection;
using LP.Persistence.Common.Interceptors;
using Microsoft.EntityFrameworkCore.Migrations;

namespace LP.Persistence.Features.Shared.Extensions;

public static class SharedPersistenceDI
{
    public static IServiceCollection AddSharedPersistence(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString("SharedConnection")
            ?? configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("SharedConnection (or DefaultConnection) not found.");

        services.Configure<DatabaseSettings>(configuration.GetSection(DatabaseSettings.SectionName));
        var dbSettings = (configuration.GetSection(DatabaseSettings.SectionName).Get<DatabaseSettings>() ?? new DatabaseSettings()).EnsureSupported();

        services.TryAddScoped<TenantConnectionInterceptor>();

        void ConfigureDbContextOptions(IServiceProvider provider, DbContextOptionsBuilder options)
        {
            if (dbSettings.Is(DatabaseProviders.PostgreSql))
            {
                options.UseNpgsql(connectionString, pgOptions =>
                {
                    pgOptions.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(30), errorCodesToAdd: null);
                    pgOptions.CommandTimeout(30);
                    pgOptions.MigrationsAssembly(Assembly.GetExecutingAssembly().FullName);
                    pgOptions.MigrationsHistoryTable("__EFMigrationsHistory_Shared");
                }).ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>();
            }

            // SQL parameter values are personal data; log them only on an explicit Development opt-in.
            if (LP.Persistence.Common.SensitiveDataLogging.IsEnabled(configuration, environment))
            {
                options.EnableSensitiveDataLogging();
            }

            options.AddInterceptors(provider.GetRequiredService<TenantConnectionInterceptor>());
        }

        if (dbSettings.Is(DatabaseProviders.PostgreSql))
        {
            services.AddDbContext<SharedDBContext, SharedPostgreSqlDBContext>(ConfigureDbContextOptions);
        }


        services.AddScoped<IEmailTemplateRepository, SharedEmailTemplateRepository>();
        services.AddScoped<IFailedMessageRepository, SharedFailedMessageRepository>();
        services.AddScoped<IPaymentRecordRepository, SharedPaymentRecordRepository>();
        services.AddScoped<IOrgSettingRepository, OrgSettingRepository>();
        services.AddScoped<ISharedUnitOfWork, SharedUnitOfWork>();

        return services;
    }
}
