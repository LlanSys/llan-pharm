using System.Net;
using System.Net.Http.Json;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    private const string RegimenPermissions = "clinical.view,clinical.register,clinical.intake,clinical.regimen,professional.review";

    [Fact]
    public async Task PrescriptionRegimenRequiresClarificationAndIndependentReviewOfTheExactRevision()
    {
        using var fixture = await ProfessionalSetup();
        var (path, product) = await PrepareRegimen(fixture);
        SetClinicalPermissions(fixture.Tech.Client, RegimenPermissions);
        var author = fixture.Tech.Client;
        var reviewer = fixture.Reviewer.Client;

        var initial = RegimenDraft(product) with { OriginalInstructions = "Synthetic source contains OD" };
        var blocked = await PostRegimen(author, path, initial);
        Assert.False(blocked.Quantity.CanReview);
        Assert.Null(blocked.Quantity.SuggestedQuantity);
        Assert.Null(blocked.Quantity.LabelPreview);
        Assert.Contains(blocked.Quantity.Reasons, item => item.Contains("shorthand", StringComparison.Ordinal));

        using (var unresolved = await reviewer.PostAsJsonAsync(path + "/review",
            new ReviewPrescriptionRegimenRequest(Guid.CreateVersion7(), blocked.Id, 4, "Synthetic source")))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, unresolved.StatusCode);
        }

        var corrected = initial with
        {
            OperationId = Guid.CreateVersion7(), ExpectedRevision = 1,
            ClarificationReference = "DEMO-PRESCRIBER-CLARIFICATION"
        };

        var draft = await PostRegimen(author, path, corrected);
        Assert.Equal(4, draft.Quantity.SuggestedQuantity);
        Assert.Contains(draft.Quantity.Reasons, item => item.Contains("4 prescribed administrations", StringComparison.Ordinal));
        Assert.NotNull(draft.Quantity.LabelPreview);
        Assert.DoesNotContain("After meals", draft.Quantity.LabelPreview, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(" OD ", draft.Quantity.LabelPreview, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(draft.Id, (await PostRegimen(author, path, corrected)).Id);
        var review = new ReviewPrescriptionRegimenRequest(Guid.CreateVersion7(), draft.Id, 4, "DEMO-CONFIRMED");

        using (var self = await author.PostAsJsonAsync(path + "/review", review))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, self.StatusCode);
        }
        SetClinicalPermissions(reviewer, "clinical.view,clinical.regimen,clinical.intake");

        using (var missingPermission = await reviewer.PostAsJsonAsync(path + "/review", review))
        {
            Assert.Equal(HttpStatusCode.Forbidden, missingPermission.StatusCode);
        }
        SetClinicalPermissions(reviewer, RegimenPermissions);

        using (var wrongQuantity = await reviewer.PostAsJsonAsync(path + "/review", review with { Quantity = 5 }))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, wrongQuantity.StatusCode);
        }

        var confirmed = await PostRegimen(reviewer, path + "/review", review);
        Assert.Equal(4, confirmed.Review!.ConfirmedQuantity);
        Assert.Equal(fixture.Reviewer.ActorId, confirmed.Review.ReviewerId);
        Assert.Equal(fixture.Policy, confirmed.Review.PolicyId);
        Assert.Equal(confirmed.Review, (await PostRegimen(reviewer, path + "/review", review)).Review);

        var revised = await PostRegimen(author, path, corrected with
        {
            OperationId = Guid.CreateVersion7(), ExpectedRevision = 2,
            Segments = [initial.Segments[0] with { MealTiming = "AfterMeals" }]
        });

        Assert.Null(revised.Review);
        Assert.Contains("after meals", revised.Quantity.LabelPreview!, StringComparison.OrdinalIgnoreCase);
        var results = await reviewer.GetFromJsonAsync<AppResponse<PageResponse<PrescriptionRegimenResponse>>>(path);
        var older = Assert.Single(results!.Data!.Items, row => row.Id == confirmed.Id);
        Assert.False(older.IsLatest);
        Assert.Equal(confirmed.Review.Label, older.Review!.Label);

        await ProPost(fixture.Manager.Client, $"policies/{fixture.Policy:D}/revoke",
            new ProfessionalReasonRequest(Guid.CreateVersion7(), "Synthetic policy withdrawal"));

        using var revoked = await reviewer.PostAsJsonAsync(path + "/review",
            review with { RevisionId = revised.Id, OperationId = Guid.CreateVersion7() });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, revoked.StatusCode);
    }

    [Fact]
    public async Task PrescriptionRegimenExplainsCalendarAndFlagsComplexOrIncompatibleQuantities()
    {
        using var fixture = await ProfessionalSetup();
        var (path, product) = await PrepareRegimen(fixture);
        var client = fixture.Reviewer.Client;
        var basis = RegimenDraft(product);
        var segment = basis.Segments[0];
        var calendar = await PostRegimen(client, path, basis with
        {
            Segments = [segment with
            {
                Schedule = "Calendar", IntervalHours = null,
                Occurrences = [segment.StartsAt, segment.StartsAt.AddHours(7)]
            }]
        });

        Assert.Equal(2, calendar.Quantity.SuggestedQuantity);
        Assert.Contains("EAT", calendar.Quantity.LabelPreview!, StringComparison.Ordinal);

        SetClinicalPermissions(fixture.Tech.Client, RegimenPermissions);
        var asNeeded = await PostRegimen(fixture.Tech.Client, path, basis with
        {
            OperationId = Guid.CreateVersion7(), LineId = Guid.CreateVersion7(),
            Segments = [segment with { Schedule = "AsNeeded", MaxIn24Hours = 2, AsNeededFor = "Synthetic symptom" }]
        });

        Assert.Null(asNeeded.Quantity.SuggestedQuantity);
        Assert.True(asNeeded.Quantity.CanReview);
        Assert.Contains("do not exceed 2 administrations", asNeeded.Quantity.LabelPreview!, StringComparison.Ordinal);

        var manual = await PostRegimen(client, path + "/review",
            new ReviewPrescriptionRegimenRequest(Guid.CreateVersion7(), asNeeded.Id, 3, "DEMO-MANUAL-QUANTITY"));

        Assert.Equal(3, manual.Review!.ConfirmedQuantity);
        Assert.Equal("DEMO-MANUAL-QUANTITY", manual.Review.EvidenceReference);
        Assert.Equal(asNeeded.Quantity.LabelPreview, manual.Review.Label);

        foreach (var pattern in new[] { "Taper", "MultiSegment" })
        {
            var multiple = await PostRegimen(client, path, basis with
            {
                OperationId = Guid.CreateVersion7(), LineId = Guid.CreateVersion7(), Pattern = pattern,
                Segments = [segment, segment with
                {
                    StartsAt = segment.EndsBefore, EndsBefore = segment.EndsBefore.AddDays(1), Dose = 0.5m
                }]
            });

            Assert.Null(multiple.Quantity.SuggestedQuantity);
            Assert.True(multiple.Quantity.CanReview);
        }

        var mismatch = await PostRegimen(client, path, basis with
        {
            OperationId = Guid.CreateVersion7(), LineId = Guid.CreateVersion7(),
            Segments = [segment with { Unit = "mg" }]
        });

        Assert.Null(mismatch.Quantity.SuggestedQuantity);
        Assert.False(mismatch.Quantity.CanReview);
        Assert.Contains(mismatch.Quantity.Reasons, item => item.Contains("concentration", StringComparison.Ordinal));

        var fractional = await PostRegimen(client, path, basis with
        {
            OperationId = Guid.CreateVersion7(), LineId = Guid.CreateVersion7(),
            Segments = [segment with { Dose = 0.125m }]
        });

        Assert.Null(fractional.Quantity.SuggestedQuantity);
        Assert.False(fractional.Quantity.CanReview);

        var branches = await Read<OwnedBranchResponse>(fixture.Data.Creator, "branches");
        var other = branches.Items.First(x => x.Id != fixture.Data.BranchId).Id;

        using (var foreign = await client.GetAsync(path.Replace(fixture.Data.BranchId.ToString("D"), other.ToString("D"),
            StringComparison.Ordinal)))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, foreign.StatusCode);
        }
        using var foreignTenant = await ProfessionalSetup();
        SetClinicalPermissions(foreignTenant.Reviewer.Client, RegimenPermissions);
        using var foreignChain = await foreignTenant.Reviewer.Client.GetAsync(path);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, foreignChain.StatusCode);
    }

    private static RecordPrescriptionRegimenRequest RegimenDraft(Guid product)
    {
        var start = new DateTimeOffset(2026, 12, 1, 6, 0, 0, TimeSpan.Zero);
        return new RecordPrescriptionRegimenRequest(Guid.CreateVersion7(), Guid.CreateVersion7(), 0, product,
            "Standard", "Fictional directions", null,
            [new("FixedInterval", 1, "tablet", "Oral", start, start.AddDays(2), 12, null, null, null, "Unspecified")]);
    }

    private static async Task<(string Path, Guid Product)> PrepareRegimen(ProfessionalFixture fixture, DateOnly? validThrough = null)
    {
        SetClinicalPermissions(fixture.Reviewer.Client, RegimenPermissions);
        var priorPath = await PrepareEvidenceDraft(fixture, validThrough);
        var path = priorPath[..^"evidence".Length] + "regimens";
        var ingredient = await Post(fixture.Data.Creator, "ingredients", new CreateIngredientRequest("DEMO-REG", "Fictional ingredient"));
        var formulation = await Post(fixture.Data.Creator, "formulations", new CreateFormulationRequest("Fictional formulation",
            "Tablet", "Oral", "Immediate", "Synthetic test source", "1", "Test use only", [new(ingredient, 1, "mg", 1, "tablet")]));

        await Post(fixture.Data.Reviewer, $"formulations/{formulation}/verify", new ApprovalRequest("Synthetic source checked"));
        var product = await Post(fixture.Data.Creator, "products", new CreateProductRequest("DEMO-REG", "Fictional regimen product",
            "Medicine", "tablet", formulation, "Fictional maker", "DEMO-REG", false, "Synthetic source", "1", "Test use only"));

        await Post(fixture.Data.Reviewer, $"products/{product}/approve", new ApprovalRequest("Synthetic product checked"));

        // Staff type names and SKUs in any case, and a typed wildcard is only text.
        foreach (var (term, found) in new[] { ("DEMO-REG", true), ("demo-reg", true), (" REGIMEN product ", true), ("DEMO_REG", false) })
        {
            using var search = await fixture.Reviewer.Client.PostAsJsonAsync(path + "/products/search", new SearchRegimenProductsRequest(term));

            Assert.True(search.IsSuccessStatusCode, await search.Content.ReadAsStringAsync());
            var result = await search.Content.ReadFromJsonAsync<AppResponse<IReadOnlyList<PrescriptionRegimenProduct>>>();
            Assert.Equal(found ? [product] : [], result!.Data!.Select(item => item.ProductId));

            var catalogue = await Read<ProductResponse>(fixture.Data.Creator, "products?search=" + Uri.EscapeDataString(term));
            Assert.Equal(found, catalogue.Items.Any(item => item.Id == product));
        }

        return (path, product);
    }

    private static async Task<PrescriptionRegimenResponse> PostRegimen(HttpClient client, string path, object request)
    {
        using var response = await client.PostAsJsonAsync(path, request);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<AppResponse<PrescriptionRegimenResponse>>())!.Data!;
    }
}
