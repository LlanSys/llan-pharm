using System;
using System.Threading.Tasks;
using LP.Domain.Features.IAM.Menus.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Features.IAM.DataContext;
using LP.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LP.Tests.Integration;

public class IamTenantIsolationTests_Postgres : IamTenantIsolationTests<PostgreSqlDbFixture>
{
    public IamTenantIsolationTests_Postgres(PostgreSqlDbFixture fixture) : base(fixture) { }
}
