using LP.Application.Features.ControlPlane.Staff;
using LP.Infrastructure.Features.ControlPlane.Staff;
using LP.Domain.Features.IAM.Users.Entities;
using LP.Domain.Features.IAM.Contracts;
using LP.Persistence.Features.IAM.Users.Stores;
using LP.Infrastructure.Configuration;
using LP.Infrastructure.Features.IAM.Users.Contracts.Implementations.Services;
using LP.Infrastructure.Features.Shared.Notifications.Contracts.Implementations.Services;
using LP.Application.Features.IAM.Users.Contracts.Interfaces;
using LP.Application.Features.Shared.Notifications.Contracts.Interfaces;
using LP.Infrastructure.Extensions;
using LP.Infrastructure.Features.IAM.AspNetCoreIdentity.CommandHandlers;
using LP.Infrastructure.Features.IAM.Users.Seeding;
using LP.Infrastructure.Features.IAM.Authorization;
using LP.Persistence.Features.IAM.DataContext;
using LP.Persistence.Features.IAM.Extensions;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Infrastructure.Features.IAM.Extensions;

public static class IamModuleDI
{
    public static IServiceCollection AddIamModule(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services.AddIamPersistence(configuration, environment);

        services.Configure<DevelopmentSeedSettings>(configuration.GetSection(DevelopmentSeedSettings.SectionName));

        services.AddIdentity<AppUser, AppRole>(DependencyInjection.ConfigureIdentityOptions)
            .AddEntityFrameworkStores<IamDBContext>()
            .AddUserStore<TenantUserStore>()
            .AddDefaultTokenProviders();

        DependencyInjection.ConfigureAuthentication(services, configuration);

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<Login>());

        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IClaimsService, ClaimsService>();
        services.AddScoped<IamDelegation>();
        services.AddScoped<IPlatformStaffService, PlatformStaffService>();
        services.AddScoped<ITenantAccountLimitProvider, TenantAccountLimitProvider>();
        services.AddScoped<IAppUserService, AppUserService>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<ISmsComposer, SmsComposer>();
        services.AddScoped<IUserContextService, UserContextService>();
        services.AddScoped<DevelopmentIdentitySeeder>();

        return services;
    }
}
