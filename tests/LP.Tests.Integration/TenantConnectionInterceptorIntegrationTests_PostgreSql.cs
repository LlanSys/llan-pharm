using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Common.Interceptors;
using LP.Persistence.Features.Shared.DataContext;
using LP.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;
using Xunit;

namespace LP.Tests.Integration;

public class TenantConnectionInterceptorIntegrationTests_PostgreSql : TenantConnectionInterceptorIntegrationTests<PostgreSqlDbFixture>
{
    public TenantConnectionInterceptorIntegrationTests_PostgreSql(PostgreSqlDbFixture fixture) : base(fixture) { }
}
