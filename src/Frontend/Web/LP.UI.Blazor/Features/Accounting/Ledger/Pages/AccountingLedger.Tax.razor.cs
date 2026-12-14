using LP.SharedKernel.Features.Accounting.Tax.Dtos;

namespace LP.UI.Blazor.Features.Accounting.Ledger.Pages;

/// <summary>Tax codes and rates, product tax classification, and VAT: the period summary, settlements and adjustments.</summary>
public partial class AccountingLedger
{
    private IReadOnlyList<TaxCodeResponse> _taxCodes = [];
    private bool _addingTaxCode;
    private string _taxCodeCode = "";
    private string _taxCodeName = "";
    private string _taxCodeTreatment = "Standard";
    private bool _taxCodeRecoverable = true;
    private string _taxCodeKra = "";
    private decimal _taxCodeRate;
    private DateTime? _taxCodeFrom;
    private Guid? _rateCodeId;
    private decimal _newRate;
    private DateTime? _newRateFrom;
    private string _newRateRounding = "HalfUp";

    private IReadOnlyList<ProductTaxResponse> _productTax = [];
    private bool _onlyUnclassified;
    private Guid? _classifyProductId;
    private Guid _classifyCodeId;
    private DateTime? _classifyFrom;
    private string _itemClass = "";
    private string _itemType = "";
    private string _packagingUnit = "";
    private string _quantityUnit = "";
    private string _originCountry = "";

    private Guid _vatPeriodId;
    private VatSummaryResponse? _vatSummary;
    private IReadOnlyList<VatSettlementResponse> _vatSettlements = [];
    private IReadOnlyList<VatAdjustmentResponse> _vatAdjustments = [];
    private bool _adjustingVat;
    private string _adjustSide = TaxValues.Input;
    private bool _adjustIncrease;
    private decimal _adjustAmount;
    private Guid _adjustAccountId;
    private Guid? _adjustBranchId;
    private DateTime? _adjustDate;
    private string _adjustReason = "";

    private IEnumerable<ProductTaxResponse> VisibleProductTax => _onlyUnclassified ? _productTax.Where(row => row.TaxCodeId is null) : _productTax;

    private async Task LoadTaxAsync()
    {
        var codes = await Api.GetAsync<IReadOnlyList<TaxCodeResponse>>($"books/{_bookId:D}/tax-codes", _lifetime.Token);
        var products = await Api.GetAsync<IReadOnlyList<ProductTaxResponse>>($"books/{_bookId:D}/product-tax", _lifetime.Token);
        var settlements = await Api.GetAsync<IReadOnlyList<VatSettlementResponse>>($"books/{_bookId:D}/vat-settlements", _lifetime.Token);
        var adjustments = await Api.GetAsync<IReadOnlyList<VatAdjustmentResponse>>($"books/{_bookId:D}/vat-adjustments", _lifetime.Token);

        if (!Accept(codes) || !Accept(products) || !Accept(settlements) || !Accept(adjustments))
        {
            return;
        }

        _taxCodes = codes.Data ?? [];
        _productTax = products.Data ?? [];
        _vatSettlements = settlements.Data ?? [];
        _vatAdjustments = adjustments.Data ?? [];
        _vatSummary = null;
        _vatPeriodId = _periods.Where(period => period.Number != 13 && period.StartDate <= DateOnly.FromDateTime(Today))
            .OrderByDescending(period => period.StartDate).FirstOrDefault()?.Id ?? Guid.Empty;
    }

    private async Task ApplyKenyaTemplateAsync()
    {
        await RunAsync(async () =>
        {
            var added = await Api.PostForAsync<int>($"books/{_bookId:D}/tax-codes/kenya-template", null, _lifetime.Token);

            if (Accept(added))
            {
                _message = added.Data == 0
                    ? "This set of books already has every Kenya VAT code."
                    : $"{added.Data} Kenya VAT code(s) added. Have the tax owner review them and confirm each KRA mapping.";
                await LoadTaxAsync();
            }
        });
    }

    private void StartTaxCode()
    {
        _addingTaxCode = true;
        _taxCodeCode = "";
        _taxCodeName = "";
        _taxCodeTreatment = "Standard";
        _taxCodeRecoverable = true;
        _taxCodeKra = "";
        _taxCodeRate = 0m;
        _taxCodeFrom = new DateTime(Today.Year, 1, 1);
    }

    private async Task CreateTaxCodeAsync()
    {
        var request = new CreateTaxCodeRequest(_bookId, _taxCodeCode.Trim(), _taxCodeName.Trim(), _taxCodeTreatment, _taxCodeRecoverable,
            string.IsNullOrWhiteSpace(_taxCodeKra) ? null : _taxCodeKra.Trim(), DateOnly.FromDateTime(_taxCodeFrom ?? Today), _taxCodeRate, "HalfUp");
        await WriteAsync(() => Api.PostAsync("tax-codes", request, _lifetime.Token), "The tax code is added.", async _ =>
        {
            _addingTaxCode = false;
            await LoadTaxAsync();
        });
    }

    private async Task ToggleTaxCodeAsync(TaxCodeResponse code)
    {
        var request = new UpdateTaxCodeRequest(code.Name, code.InputRecoverable, !code.IsActive, code.KraTaxType);
        await WriteAsync(() => Api.PutAsync($"tax-codes/{code.Id:D}", request, _lifetime.Token),
            code.IsActive ? "The tax code is inactive. New postings cannot use it." : "The tax code is active again.", async _ => await LoadTaxAsync());
    }

    private async Task ConfirmKraAsync(TaxCodeResponse code)
    {
        await WriteAsync(() => Api.PostAsync($"tax-codes/{code.Id:D}/confirm-kra", null, _lifetime.Token),
            $"The KRA tax type of {code.Code} is recorded as confirmed.", async _ => await LoadTaxAsync());
    }

    private void StartRate(TaxCodeResponse code)
    {
        _rateCodeId = code.Id;
        _newRate = code.CurrentRate ?? 0m;
        _newRateFrom = Today.AddDays(1);
        _newRateRounding = code.Rates.FirstOrDefault()?.Rounding ?? "HalfUp";
    }

    private async Task AddRateAsync()
    {
        if (_rateCodeId is not { } codeId)
        {
            return;
        }

        var request = new AddTaxRateRequest(DateOnly.FromDateTime(_newRateFrom ?? Today), _newRate, _newRateRounding);
        await WriteAsync(() => Api.PostAsync($"tax-codes/{codeId:D}/rates", request, _lifetime.Token),
            "The new rate is added. Lines already posted keep the rate they were taxed at.", async _ =>
            {
                _rateCodeId = null;
                await LoadTaxAsync();
            });
    }

    private void StartClassify(ProductTaxResponse row)
    {
        _classifyProductId = row.ProductId;
        _classifyCodeId = row.TaxCodeId ?? _taxCodes.FirstOrDefault(code => code.IsActive)?.Id ?? Guid.Empty;
        _classifyFrom = row.EffectiveFrom is null ? new DateTime(Today.Year, 1, 1) : Today.AddDays(1);
        _itemClass = row.ItemClassCode ?? "";
        _itemType = row.ItemTypeCode ?? "";
        _packagingUnit = row.PackagingUnitCode ?? "";
        _quantityUnit = row.QuantityUnitCode ?? "";
        _originCountry = row.OriginCountryCode ?? "";
    }

    private async Task ClassifyAsync()
    {
        if (_classifyProductId is not { } productId)
        {
            return;
        }

        var request = new SetProductTaxRequest(_bookId, productId, _classifyCodeId, DateOnly.FromDateTime(_classifyFrom ?? Today), Text(_itemClass),
            Text(_itemType), Text(_packagingUnit), Text(_quantityUnit), Text(_originCountry));
        await WriteAsync(() => Api.PostAsync("product-tax", request, _lifetime.Token), "The product's tax classification is recorded.", async _ =>
        {
            _classifyProductId = null;
            await LoadTaxAsync();
        });
    }

    private async Task VatPeriodAsync(Guid periodId)
    {
        _vatPeriodId = periodId;
        await RunAsync(LoadVatSummaryAsync);
    }

    private async Task LoadVatSummaryAsync()
    {
        if (_vatPeriodId == Guid.Empty)
        {
            return;
        }

        var summary = await Api.GetAsync<VatSummaryResponse>($"books/{_bookId:D}/vat-summary?periodId={_vatPeriodId:D}", _lifetime.Token);

        if (Accept(summary))
        {
            _vatSummary = summary.Data;
        }
    }

    private async Task PrepareSettlementAsync()
    {
        await WriteAsync(() => Api.PostAsync("vat-settlements", new PrepareVatSettlementRequest(_bookId, _vatPeriodId), _lifetime.Token),
            "The VAT settlement is prepared. Someone else posts it.", async _ => await ReloadVatAsync());
    }

    private async Task PostSettlementAsync(VatSettlementResponse row)
    {
        await WriteAsync(() => Api.PostAsync($"vat-settlements/{row.Id:D}/post", null, _lifetime.Token),
            "The VAT settlement is posted to VAT payable.", async _ => await ReloadVatAsync());
    }

    private async Task DiscardSettlementAsync(VatSettlementResponse row)
    {
        await WriteAsync(() => Api.PostAsync($"vat-settlements/{row.Id:D}/discard", null, _lifetime.Token),
            "The draft VAT settlement is discarded.", async _ => await ReloadVatAsync());
    }

    private void StartVatAdjustment()
    {
        _adjustingVat = true;
        _adjustSide = TaxValues.Input;
        _adjustIncrease = false;
        _adjustAmount = 0m;
        _adjustAccountId = Guid.Empty;
        _adjustBranchId = null;
        _adjustDate = Today;
        _adjustReason = "";
    }

    private async Task CreateVatAdjustmentAsync()
    {
        var request = new CreateVatAdjustmentRequest(_bookId, _adjustSide, _adjustIncrease, _adjustAmount, _adjustAccountId, _adjustBranchId,
            DateOnly.FromDateTime(_adjustDate ?? Today), _adjustReason.Trim());
        await WriteAsync(() => Api.PostAsync("vat-adjustments", request, _lifetime.Token), "The VAT adjustment is prepared. Someone else posts it.",
            async _ =>
            {
                _adjustingVat = false;
                await ReloadVatAsync();
            });
    }

    private async Task PostVatAdjustmentAsync(VatAdjustmentResponse row)
    {
        await WriteAsync(() => Api.PostAsync($"vat-adjustments/{row.Id:D}/post", null, _lifetime.Token), "The VAT adjustment is posted.",
            async _ => await ReloadVatAsync());
    }

    private async Task DiscardVatAdjustmentAsync(VatAdjustmentResponse row)
    {
        await WriteAsync(() => Api.PostAsync($"vat-adjustments/{row.Id:D}/discard", null, _lifetime.Token),
            "The draft VAT adjustment is discarded.", async _ => await ReloadVatAsync());
    }

    private async Task ReloadVatAsync()
    {
        var settlements = await Api.GetAsync<IReadOnlyList<VatSettlementResponse>>($"books/{_bookId:D}/vat-settlements", _lifetime.Token);
        var adjustments = await Api.GetAsync<IReadOnlyList<VatAdjustmentResponse>>($"books/{_bookId:D}/vat-adjustments", _lifetime.Token);

        if (Accept(settlements) && Accept(adjustments))
        {
            _vatSettlements = settlements.Data ?? [];
            _vatAdjustments = adjustments.Data ?? [];
        }

        await LoadVatSummaryAsync();
    }

    private string PeriodLabel(Guid periodId)
    {
        return _periods.FirstOrDefault(period => period.Id == periodId) is { } period ? $"{period.Year}-{period.Number:00}" : "";
    }

    private static string TreatmentLabel(string treatment)
    {
        return treatment switch
        {
            "ZeroRated" => "Zero-rated",
            "OutOfScope" => "Out of scope",
            _ => treatment
        };
    }

    private static string ItemFields(ProductTaxResponse row)
    {
        return string.Join(" / ", new[] { row.ItemClassCode, row.ItemTypeCode, row.PackagingUnitCode, row.QuantityUnitCode, row.OriginCountryCode }
            .Where(value => value is not null));
    }

    private static string? Text(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
