using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Operations.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class CatalogAndStockFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LegalOwnerId",
                schema: "operations",
                table: "Branches",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                schema: "operations",
                table: "Branches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Africa/Nairobi");

            migrationBuilder.CreateTable(
                name: "CatalogFormulation",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    DosageForm = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Route = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Release = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Source = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    SourceVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    PermittedUse = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    VerifiedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    VerifiedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    VerificationEvidence = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0]),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogFormulation", x => x.Id);
                    table.UniqueConstraint("AK_CatalogFormulation_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_CatalogFormulation_Invariant", "(\"VerifiedBy\" IS NULL OR \"VerifiedBy\" <> \"CreatedBy\")");
                });

            migrationBuilder.CreateTable(
                name: "CatalogIngredient",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0]),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogIngredient", x => x.Id);
                    table.UniqueConstraint("AK_CatalogIngredient_TenantId_Id", x => new { x.TenantId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "InventoryEvent",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Canonical = table.Column<string>(type: "character varying(200000)", maxLength: 200000, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryEvent", x => x.Id);
                    table.UniqueConstraint("AK_InventoryEvent_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_InventoryEvent_ReceiptReference", "\"Kind\" <> 'TransferReceived' OR (\"Reference\" IS NOT NULL AND length(\"Reference\") > 0)");
                });

            migrationBuilder.CreateTable(
                name: "LegalOwner",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    RegistrationReference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0]),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegalOwner", x => x.Id);
                    table.UniqueConstraint("AK_LegalOwner_TenantId_Id", x => new { x.TenantId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "CatalogProduct",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Sku = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Category = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    BaseUnit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    FormulationId = table.Column<Guid>(type: "uuid", nullable: true),
                    Manufacturer = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    RegistrationReference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    WholeContainerOnly = table.Column<bool>(type: "boolean", nullable: false),
                    Source = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    SourceVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    PermittedUse = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    ApprovedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ApprovalEvidence = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0]),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogProduct", x => x.Id);
                    table.UniqueConstraint("AK_CatalogProduct_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_CatalogProduct_Invariant", "(\"ApprovedBy\" IS NULL OR \"ApprovedBy\" <> \"CreatedBy\")");
                    table.ForeignKey(
                        name: "FK_CatalogProduct_CatalogFormulation_TenantId_FormulationId",
                        columns: x => new { x.TenantId, x.FormulationId },
                        principalSchema: "operations",
                        principalTable: "CatalogFormulation",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FormulationComponent",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FormulationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IngredientId = table.Column<Guid>(type: "uuid", nullable: false),
                    Numerator = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    NumeratorUnit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Denominator = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    DenominatorUnit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0]),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FormulationComponent", x => x.Id);
                    table.UniqueConstraint("AK_FormulationComponent_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_FormulationComponent_Invariant", "\"Numerator\" > 0 AND \"Denominator\" > 0");
                    table.ForeignKey(
                        name: "FK_FormulationComponent_CatalogFormulation_TenantId_Formulatio~",
                        columns: x => new { x.TenantId, x.FormulationId },
                        principalSchema: "operations",
                        principalTable: "CatalogFormulation",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FormulationComponent_CatalogIngredient_TenantId_IngredientId",
                        columns: x => new { x.TenantId, x.IngredientId },
                        principalSchema: "operations",
                        principalTable: "CatalogIngredient",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockLocation",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalOwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0]),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockLocation", x => x.Id);
                    table.UniqueConstraint("AK_StockLocation_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_StockLocation_Branches_TenantId_BranchId",
                        columns: x => new { x.TenantId, x.BranchId },
                        principalSchema: "operations",
                        principalTable: "Branches",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockLocation_LegalOwner_TenantId_LegalOwnerId",
                        columns: x => new { x.TenantId, x.LegalOwnerId },
                        principalSchema: "operations",
                        principalTable: "LegalOwner",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductPack",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UnitsPerPack = table.Column<long>(type: "bigint", nullable: false),
                    BaseUnit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Barcode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0]),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductPack", x => x.Id);
                    table.UniqueConstraint("AK_ProductPack_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_ProductPack_Invariant", "\"UnitsPerPack\" > 0");
                    table.ForeignKey(
                        name: "FK_ProductPack_CatalogProduct_TenantId_ProductId",
                        columns: x => new { x.TenantId, x.ProductId },
                        principalSchema: "operations",
                        principalTable: "CatalogProduct",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockBatch",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalOwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Lot = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsBlocked = table.Column<bool>(type: "boolean", nullable: false),
                    RestrictionReason = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0]),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockBatch", x => x.Id);
                    table.UniqueConstraint("AK_StockBatch_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_StockBatch_CatalogProduct_TenantId_ProductId",
                        columns: x => new { x.TenantId, x.ProductId },
                        principalSchema: "operations",
                        principalTable: "CatalogProduct",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockBatch_LegalOwner_TenantId_LegalOwnerId",
                        columns: x => new { x.TenantId, x.LegalOwnerId },
                        principalSchema: "operations",
                        principalTable: "LegalOwner",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockDocument",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CancelledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CancelledBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CancellationReason = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    LegalOwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    LocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Reason = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    Canonical = table.Column<string>(type: "character varying(200000)", maxLength: 200000, nullable: false),
                    PostedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PostedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ApprovalEvidence = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockDocument", x => x.Id);
                    table.UniqueConstraint("AK_StockDocument_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StockDocument_Invariant", "(\"PostedBy\" IS NULL OR \"PostedBy\" <> \"CreatedBy\") AND (\"PostedAt\" IS NULL OR \"CancelledAt\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_StockDocument_LegalOwner_TenantId_LegalOwnerId",
                        columns: x => new { x.TenantId, x.LegalOwnerId },
                        principalSchema: "operations",
                        principalTable: "LegalOwner",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockDocument_StockLocation_TenantId_LocationId",
                        columns: x => new { x.TenantId, x.LocationId },
                        principalSchema: "operations",
                        principalTable: "StockLocation",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockTransfer",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CancelledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CancelledBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CancellationReason = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    LegalOwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    DestinationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Canonical = table.Column<string>(type: "character varying(100000)", maxLength: 100000, nullable: false),
                    ApprovedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ApprovalEvidence = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    IssuedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    IssueOperationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockTransfer", x => x.Id);
                    table.UniqueConstraint("AK_StockTransfer_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StockTransfer_Invariant", "\"SourceId\" <> \"DestinationId\" AND (\"ApprovedBy\" IS NULL OR \"ApprovedBy\" <> \"CreatedBy\") AND (\"IssuedAt\" IS NULL OR (\"ApprovedAt\" IS NOT NULL AND \"CancelledAt\" IS NULL))");
                    table.ForeignKey(
                        name: "FK_StockTransfer_LegalOwner_TenantId_LegalOwnerId",
                        columns: x => new { x.TenantId, x.LegalOwnerId },
                        principalSchema: "operations",
                        principalTable: "LegalOwner",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockTransfer_StockLocation_TenantId_DestinationId",
                        columns: x => new { x.TenantId, x.DestinationId },
                        principalSchema: "operations",
                        principalTable: "StockLocation",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockTransfer_StockLocation_TenantId_SourceId",
                        columns: x => new { x.TenantId, x.SourceId },
                        principalSchema: "operations",
                        principalTable: "StockLocation",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockBalance",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockBalance", x => x.Id);
                    table.UniqueConstraint("AK_StockBalance_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StockBalance_Invariant", "\"Quantity\" >= 0");
                    table.ForeignKey(
                        name: "FK_StockBalance_StockBatch_TenantId_BatchId",
                        columns: x => new { x.TenantId, x.BatchId },
                        principalSchema: "operations",
                        principalTable: "StockBatch",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockBalance_StockLocation_TenantId_LocationId",
                        columns: x => new { x.TenantId, x.LocationId },
                        principalSchema: "operations",
                        principalTable: "StockLocation",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockMovement",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalOwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    LocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Delta = table.Column<long>(type: "bigint", nullable: false),
                    ProductSnapshot = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    BaseUnit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    BaseUnitCost = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: true),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockMovement", x => x.Id);
                    table.UniqueConstraint("AK_StockMovement_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StockMovement_Invariant", "\"Delta\" <> 0");
                    table.ForeignKey(
                        name: "FK_StockMovement_InventoryEvent_TenantId_OperationId",
                        columns: x => new { x.TenantId, x.OperationId },
                        principalSchema: "operations",
                        principalTable: "InventoryEvent",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovement_LegalOwner_TenantId_LegalOwnerId",
                        columns: x => new { x.TenantId, x.LegalOwnerId },
                        principalSchema: "operations",
                        principalTable: "LegalOwner",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovement_StockBatch_TenantId_BatchId",
                        columns: x => new { x.TenantId, x.BatchId },
                        principalSchema: "operations",
                        principalTable: "StockBatch",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovement_StockLocation_TenantId_LocationId",
                        columns: x => new { x.TenantId, x.LocationId },
                        principalSchema: "operations",
                        principalTable: "StockLocation",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockDocumentLine",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Delta = table.Column<long>(type: "bigint", nullable: false),
                    ExpectedQuantity = table.Column<long>(type: "bigint", nullable: true),
                    EnteredQuantity = table.Column<long>(type: "bigint", nullable: false),
                    PackFactor = table.Column<long>(type: "bigint", nullable: false),
                    BaseUnitCost = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    ProductSnapshot = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    BaseUnit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockDocumentLine", x => x.Id);
                    table.UniqueConstraint("AK_StockDocumentLine_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StockDocumentLine_Invariant", "\"Delta\" <> 0 AND \"PackFactor\" > 0 AND \"BaseUnitCost\" >= 0");
                    table.ForeignKey(
                        name: "FK_StockDocumentLine_StockBatch_TenantId_BatchId",
                        columns: x => new { x.TenantId, x.BatchId },
                        principalSchema: "operations",
                        principalTable: "StockBatch",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockDocumentLine_StockDocument_TenantId_DocumentId",
                        columns: x => new { x.TenantId, x.DocumentId },
                        principalSchema: "operations",
                        principalTable: "StockDocument",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockTransferLine",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TransferId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<long>(type: "bigint", nullable: false),
                    Received = table.Column<long>(type: "bigint", nullable: false),
                    ProductSnapshot = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    BaseUnit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockTransferLine", x => x.Id);
                    table.UniqueConstraint("AK_StockTransferLine_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StockTransferLine_Invariant", "\"Quantity\" > 0 AND \"Received\" >= 0 AND \"Received\" <= \"Quantity\"");
                    table.ForeignKey(
                        name: "FK_StockTransferLine_StockBatch_TenantId_BatchId",
                        columns: x => new { x.TenantId, x.BatchId },
                        principalSchema: "operations",
                        principalTable: "StockBatch",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockTransferLine_StockTransfer_TenantId_TransferId",
                        columns: x => new { x.TenantId, x.TransferId },
                        principalSchema: "operations",
                        principalTable: "StockTransfer",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Branches_TenantId_LegalOwnerId",
                schema: "operations",
                table: "Branches",
                columns: new[] { "TenantId", "LegalOwnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_CatalogIngredient_TenantId_Code",
                schema: "operations",
                table: "CatalogIngredient",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CatalogProduct_TenantId_FormulationId",
                schema: "operations",
                table: "CatalogProduct",
                columns: new[] { "TenantId", "FormulationId" });

            migrationBuilder.CreateIndex(
                name: "IX_CatalogProduct_TenantId_Sku",
                schema: "operations",
                table: "CatalogProduct",
                columns: new[] { "TenantId", "Sku" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FormulationComponent_TenantId_FormulationId",
                schema: "operations",
                table: "FormulationComponent",
                columns: new[] { "TenantId", "FormulationId" });

            migrationBuilder.CreateIndex(
                name: "IX_FormulationComponent_TenantId_IngredientId",
                schema: "operations",
                table: "FormulationComponent",
                columns: new[] { "TenantId", "IngredientId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryEvent_TenantId_Kind_SourceId_Reference",
                schema: "operations",
                table: "InventoryEvent",
                columns: new[] { "TenantId", "Kind", "SourceId", "Reference" },
                unique: true,
                filter: "\"Reference\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LegalOwner_TenantId_Code",
                schema: "operations",
                table: "LegalOwner",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductPack_TenantId_Barcode",
                schema: "operations",
                table: "ProductPack",
                columns: new[] { "TenantId", "Barcode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductPack_TenantId_ProductId",
                schema: "operations",
                table: "ProductPack",
                columns: new[] { "TenantId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockBalance_TenantId_BatchId",
                schema: "operations",
                table: "StockBalance",
                columns: new[] { "TenantId", "BatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockBalance_TenantId_LocationId_BatchId",
                schema: "operations",
                table: "StockBalance",
                columns: new[] { "TenantId", "LocationId", "BatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockBatch_TenantId_LegalOwnerId_ProductId_Lot",
                schema: "operations",
                table: "StockBatch",
                columns: new[] { "TenantId", "LegalOwnerId", "ProductId", "Lot" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockBatch_TenantId_ProductId",
                schema: "operations",
                table: "StockBatch",
                columns: new[] { "TenantId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockDocument_TenantId_LegalOwnerId_Kind_Reference",
                schema: "operations",
                table: "StockDocument",
                columns: new[] { "TenantId", "LegalOwnerId", "Kind", "Reference" },
                unique: true,
                filter: "\"CancelledAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StockDocument_TenantId_LocationId",
                schema: "operations",
                table: "StockDocument",
                columns: new[] { "TenantId", "LocationId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockDocumentLine_TenantId_BatchId",
                schema: "operations",
                table: "StockDocumentLine",
                columns: new[] { "TenantId", "BatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockDocumentLine_TenantId_DocumentId_BatchId",
                schema: "operations",
                table: "StockDocumentLine",
                columns: new[] { "TenantId", "DocumentId", "BatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockLocation_TenantId_BranchId_Code",
                schema: "operations",
                table: "StockLocation",
                columns: new[] { "TenantId", "BranchId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockLocation_TenantId_LegalOwnerId",
                schema: "operations",
                table: "StockLocation",
                columns: new[] { "TenantId", "LegalOwnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovement_TenantId_BatchId",
                schema: "operations",
                table: "StockMovement",
                columns: new[] { "TenantId", "BatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovement_TenantId_LegalOwnerId",
                schema: "operations",
                table: "StockMovement",
                columns: new[] { "TenantId", "LegalOwnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovement_TenantId_LocationId",
                schema: "operations",
                table: "StockMovement",
                columns: new[] { "TenantId", "LocationId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovement_TenantId_OperationId_LocationId_BatchId",
                schema: "operations",
                table: "StockMovement",
                columns: new[] { "TenantId", "OperationId", "LocationId", "BatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockTransfer_TenantId_DestinationId",
                schema: "operations",
                table: "StockTransfer",
                columns: new[] { "TenantId", "DestinationId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockTransfer_TenantId_LegalOwnerId_Reference",
                schema: "operations",
                table: "StockTransfer",
                columns: new[] { "TenantId", "LegalOwnerId", "Reference" },
                unique: true,
                filter: "\"CancelledAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransfer_TenantId_SourceId",
                schema: "operations",
                table: "StockTransfer",
                columns: new[] { "TenantId", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockTransferLine_TenantId_BatchId",
                schema: "operations",
                table: "StockTransferLine",
                columns: new[] { "TenantId", "BatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockTransferLine_TenantId_TransferId_BatchId",
                schema: "operations",
                table: "StockTransferLine",
                columns: new[] { "TenantId", "TransferId", "BatchId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Branches_LegalOwner_TenantId_LegalOwnerId",
                schema: "operations",
                table: "Branches",
                columns: new[] { "TenantId", "LegalOwnerId" },
                principalSchema: "operations",
                principalTable: "LegalOwner",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Branches_LegalOwner_TenantId_LegalOwnerId",
                schema: "operations",
                table: "Branches");

            migrationBuilder.DropTable(
                name: "FormulationComponent",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "ProductPack",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "StockBalance",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "StockDocumentLine",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "StockMovement",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "StockTransferLine",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "CatalogIngredient",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "StockDocument",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "InventoryEvent",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "StockBatch",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "StockTransfer",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "CatalogProduct",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "StockLocation",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "CatalogFormulation",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "LegalOwner",
                schema: "operations");

            migrationBuilder.DropIndex(
                name: "IX_Branches_TenantId_LegalOwnerId",
                schema: "operations",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "LegalOwnerId",
                schema: "operations",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                schema: "operations",
                table: "Branches");
        }
    }
}
