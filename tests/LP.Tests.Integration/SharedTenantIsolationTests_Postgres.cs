using LP.Domain.Features.Shared.OrgSettings.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Features.Shared.DataContext;
using LP.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using Xunit;

namespace LP.Tests.Integration;

public class SharedTenantIsolationTests_Postgres : SharedTenantIsolationTests<PostgreSqlDbFixture>
{
    public SharedTenantIsolationTests_Postgres(PostgreSqlDbFixture fixture) : base(fixture) { }
}
