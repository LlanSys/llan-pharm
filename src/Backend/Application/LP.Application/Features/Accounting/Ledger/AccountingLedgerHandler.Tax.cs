using LP.Application.Features.Accounting.Tax;
using LP.Domain.Features.Accounting.Tax;
using LP.Domain.Features.Accounting.Tax.Entities;
using LP.Domain.Features.Accounting.Tax.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    private DateOnly Today => DateOnly.FromDateTime(Now.UtcDateTime);

    public async Task<AppResponse<IReadOnlyList<TaxCodeResponse>>> Handle(GetTaxCodesQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<TaxCodeResponse>>("Set of books not found.");
        }

        var codes = await unit.TaxCodes.ListAsync(query => query.Where(code => code.BookId == request.BookId).OrderBy(code => code.Code), ct)
            .ConfigureAwait(false);
        var rates = (await unit.TaxRates.ListAsync(query => query.Where(rate => rate.BookId == request.BookId), ct).ConfigureAwait(false))
            .ToLookup(rate => rate.TaxCodeId);
        var today = Today;
        var names = await NamesAsync(codes.Select(code => code.KraConfirmedBy), ct).ConfigureAwait(false);
        return AppResponses.Success<IReadOnlyList<TaxCodeResponse>>(codes.Select(code => new TaxCodeResponse(code.Id, code.BookId, code.Code,
            code.Name, code.Treatment.ToString(), code.InputRecoverable, code.IsActive, code.KraTaxType, code.IsKraConfirmed, code.KraConfirmedBy,
            Name(names, code.KraConfirmedBy), code.KraConfirmedAt, TaxRate.InForce(rates[code.Id], today)?.RatePercent,
            rates[code.Id].OrderByDescending(rate => rate.EffectiveFrom).Select(rate => new TaxRateResponse(rate.Id, rate.EffectiveFrom,
                rate.RatePercent, rate.Rounding.ToString(), rate.CreatedBy, rate.CreatedAt)).ToArray())).ToArray());
    }

    public async Task<AppResponse<int>> Handle(ApplyKenyaTaxTemplateCommand request, CancellationToken ct)
    {
        return await unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockBookAsync(request.BookId, ct).ConfigureAwait(false);

            if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
            {
                return AppResponses.Failure<int>("Set of books not found.");
            }

            var existing = (await unit.TaxCodes.ListAsync(query => query.Where(code => code.BookId == request.BookId), ct).ConfigureAwait(false))
                .Select(code => code.Code).ToHashSet(StringComparer.Ordinal);
            var added = 0;

            foreach (var item in KenyaTaxTemplate.Codes.Where(item => !existing.Contains(item.Code)))
            {
                var code = new TaxCode(request.BookId, item.Code, item.Name, item.Treatment, item.InputRecoverable, item.KraTaxType, Actor)
                {
                    TenantId = tenant.TenantId
                };
                await unit.TaxCodes.CreateAsync(code, ct).ConfigureAwait(false);
                await unit.TaxRates.CreateAsync(new TaxRate(request.BookId, code.Id, KenyaTaxTemplate.EffectiveFrom, item.RatePercent,
                    TaxRounding.HalfUp, Actor) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);
                added++;
            }

            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return AppResponses.Success(added);
        }, ct).ConfigureAwait(false);
    }

    public Task<AppResponse<Guid>> Handle(CreateTaxCodeCommand request, CancellationToken ct)
    {
        var input = request.Request;
        return WriteAsync(input.BookId, async () =>
        {
            if (await BookAsync(input.BookId, ct).ConfigureAwait(false) is null)
            {
                return Fail("Set of books not found.");
            }

            var value = input.Code.Trim().ToUpperInvariant();

            if (await unit.TaxCodes.AnyAsync(code => code.BookId == input.BookId && code.Code == value, ct).ConfigureAwait(false))
            {
                return Fail("This set of books already has a tax code with that code.");
            }

            var code = new TaxCode(input.BookId, value, input.Name, Enum.Parse<TaxTreatment>(input.Treatment), input.InputRecoverable,
                input.KraTaxType, Actor) { TenantId = tenant.TenantId };

            if (!code.AcceptsRate(input.RatePercent))
            {
                return Fail(RateRule(code.Treatment));
            }

            await unit.TaxCodes.CreateAsync(code, ct).ConfigureAwait(false);
            await unit.TaxRates.CreateAsync(new TaxRate(input.BookId, code.Id, input.EffectiveFrom, input.RatePercent,
                Enum.Parse<TaxRounding>(input.Rounding), Actor) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);
            return await SaveAsync(code.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<Guid>> Handle(UpdateTaxCodeCommand request, CancellationToken ct)
    {
        var located = await unit.TaxCodes.FirstOrDefaultAsync(code => code.Id == request.Id, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("Tax code not found.");
        }

        return await WriteAsync(located.BookId, async () =>
        {
            var code = await unit.TaxCodes.FindByIdAsync(request.Id, ct).ConfigureAwait(false);
            var input = request.Request;
            code!.Update(input.Name, input.InputRecoverable, input.IsActive, input.KraTaxType, Actor, Now);
            return await SaveAsync(code.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(AddTaxRateCommand request, CancellationToken ct)
    {
        var located = await unit.TaxCodes.FirstOrDefaultAsync(code => code.Id == request.Id, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("Tax code not found.");
        }

        return await WriteAsync(located.BookId, async () =>
        {
            var input = request.Request;
            var latest = (await unit.TaxRates.ListAsync(query => query.Where(rate => rate.TaxCodeId == located.Id), ct).ConfigureAwait(false))
                .MaxBy(rate => rate.EffectiveFrom);

            if (latest is not null && input.EffectiveFrom <= latest.EffectiveFrom)
            {
                return Fail($"A new rate starts after the latest one ({latest.EffectiveFrom:yyyy-MM-dd}). Rates already set are never changed.");
            }

            if (!located.AcceptsRate(input.RatePercent))
            {
                return Fail(RateRule(located.Treatment));
            }

            var rate = new TaxRate(located.BookId, located.Id, input.EffectiveFrom, input.RatePercent, Enum.Parse<TaxRounding>(input.Rounding), Actor)
            {
                TenantId = tenant.TenantId
            };
            await unit.TaxRates.CreateAsync(rate, ct).ConfigureAwait(false);
            return await SaveAsync(rate.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(ConfirmKraMappingCommand request, CancellationToken ct)
    {
        var code = await unit.TaxCodes.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

        if (code is null)
        {
            return Fail("Tax code not found.");
        }

        return code.ConfirmKraMapping(Actor, Now)
            ? await SaveAsync(code.Id, ct).ConfigureAwait(false)
            : Fail("Enter the KRA tax type before confirming it.");
    }

    public async Task<AppResponse<IReadOnlyList<ProductTaxResponse>>> Handle(GetProductTaxQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<ProductTaxResponse>>("Set of books not found.");
        }

        var products = await directory.ListProductsAsync(ct).ConfigureAwait(false);
        var classes = (await unit.ProductTaxClasses.ListAsync(query => query.Where(row => row.BookId == request.BookId), ct).ConfigureAwait(false))
            .ToLookup(row => row.ProductId);
        var codes = (await unit.TaxCodes.ListAsync(query => query.Where(code => code.BookId == request.BookId), ct).ConfigureAwait(false))
            .ToDictionary(code => code.Id, code => code.Code);
        var today = Today;
        return AppResponses.Success<IReadOnlyList<ProductTaxResponse>>(products.Select(product =>
        {
            var rows = classes[product.Id].ToArray();
            var current = ProductTaxClass.InForce(rows, today);
            var next = rows.Where(row => row.EffectiveFrom > today).MinBy(row => row.EffectiveFrom);
            return new ProductTaxResponse(product.Id, product.Sku, product.Name, product.Category, product.IsActive, current?.TaxCodeId,
                current is null ? null : codes.GetValueOrDefault(current.TaxCodeId), current?.EffectiveFrom, current?.ItemClassCode,
                current?.ItemTypeCode, current?.PackagingUnitCode, current?.QuantityUnitCode, current?.OriginCountryCode, next?.EffectiveFrom,
                rows.Length);
        }).ToArray());
    }

    public Task<AppResponse<Guid>> Handle(SetProductTaxCommand request, CancellationToken ct)
    {
        var input = request.Request;
        return WriteAsync(input.BookId, async () =>
        {
            if (await BookAsync(input.BookId, ct).ConfigureAwait(false) is null)
            {
                return Fail("Set of books not found.");
            }

            var product = (await directory.ListProductsAsync(ct).ConfigureAwait(false)).FirstOrDefault(item => item.Id == input.ProductId);

            if (product is null)
            {
                return Fail("Choose an approved catalog product.");
            }

            var code = await unit.TaxCodes.FirstOrDefaultAsync(item => item.Id == input.TaxCodeId && item.BookId == input.BookId, ct).ConfigureAwait(false);

            if (code is null || !code.IsActive)
            {
                return Fail("Choose an active tax code of this set of books.");
            }

            var latest = (await unit.ProductTaxClasses.ListAsync(query => query.Where(row => row.BookId == input.BookId
                && row.ProductId == input.ProductId), ct).ConfigureAwait(false)).MaxBy(row => row.EffectiveFrom);

            if (latest is not null && input.EffectiveFrom <= latest.EffectiveFrom)
            {
                return Fail($"A new classification starts after the latest one ({latest.EffectiveFrom:yyyy-MM-dd}). Classifications already set are never changed.");
            }

            var row = new ProductTaxClass(input.BookId, product.Id, $"{product.Sku} {product.Name}", code.Id, input.EffectiveFrom,
                new EtimsItemFields(input.ItemClassCode, input.ItemTypeCode, input.PackagingUnitCode, input.QuantityUnitCode,
                    input.OriginCountryCode), Actor) { TenantId = tenant.TenantId };
            await unit.ProductTaxClasses.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<TaxQuoteResponse>> Handle(GetTaxQuoteQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<TaxQuoteResponse>("Set of books not found.");
        }

        var codeId = request.TaxCodeId;

        if (request.ProductId is { } productId)
        {
            var rows = await unit.ProductTaxClasses.ListAsync(query => query.Where(row => row.BookId == request.BookId && row.ProductId == productId), ct)
                .ConfigureAwait(false);
            codeId = ProductTaxClass.InForce(rows, request.Date)?.TaxCodeId;

            if (codeId is null)
            {
                return AppResponses.Failure<TaxQuoteResponse>($"This product has no tax code in this set of books on {request.Date:yyyy-MM-dd}. Classify it first.");
            }
        }

        var code = await unit.TaxCodes.FirstOrDefaultAsync(item => item.Id == codeId && item.BookId == request.BookId, ct).ConfigureAwait(false);

        if (code is null)
        {
            return AppResponses.Failure<TaxQuoteResponse>("Choose a tax code of this set of books.");
        }

        var rate = TaxRate.InForce(await unit.TaxRates.ListAsync(query => query.Where(item => item.TaxCodeId == code.Id), ct).ConfigureAwait(false),
            request.Date);

        if (rate is null)
        {
            return AppResponses.Failure<TaxQuoteResponse>($"Tax code {code.Code} has no rate in force on {request.Date:yyyy-MM-dd}.");
        }

        var direction = Enum.Parse<TaxDirection>(request.Direction);
        return AppResponses.Success(new TaxQuoteResponse(code.Id, code.Code, code.Treatment.ToString(), rate.RatePercent, rate.Rounding.ToString(),
            request.Amount, rate.Compute(request.Amount), direction == TaxDirection.Input && code.InputRecoverable));
    }

    private static string RateRule(TaxTreatment treatment)
    {
        return treatment == TaxTreatment.Standard
            ? "A standard-rated code takes a rate above 0 and up to 100 percent."
            : "Zero-rated, exempt and out-of-scope codes take a rate of 0 percent.";
    }
}
