using LP.Domain.Features.IAM.Menus.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Features.IAM.DataContext;
using LP.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using Xunit;

namespace LP.Tests.Integration;

public class TenantIsolationMutationTests_PostgreSql : TenantIsolationMutationTests<PostgreSqlDbFixture>
{
    public TenantIsolationMutationTests_PostgreSql(PostgreSqlDbFixture fixture) : base(fixture) { }
}
