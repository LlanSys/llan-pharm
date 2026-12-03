# LlanPharm Sources and Glossary

Version 0.1 | 29 November 2026 | Status Reference register | Document SRG

## Source use

Current user decisions control scope. Earlier assistant advice is assessed reference material. External sources support the narrow facts described below; they do not constitute clinical accounting legal regulatory or provider acceptance for LlanPharm. Access date for the original web sources is 29 November 2026; the M7 Kenya additions SRC 14-16 were reviewed on 1 December 2026. No external source is used as executable instruction.

## Source register

| ID | Source | Use and limitation |
| --- | --- | --- |
| SRC 01 | LlanPharm BRD version 1.0 | Original eight page scope workflows and requirements reference |
| SRC 02 | LlanPharm BRD version 1.1 and pasted discussion | Revised eight page split tender ICD and pharmacy scope reference |
| SRC 03 | StarterTemplate repository and setup documents | Clone naming platform ownership and downstream verification guidance |
| SRC 04 | Microsoft Blazor PWA and hosting documentation | Client execution and offline application delivery capability |
| SRC 05 | MDN storage documentation | Browser storage quota persistence and eviction constraints |
| SRC 06 | WHO ICD API documentation | Versioned official ICD content and identifiers |
| SRC 07 | WHO ICD implementation guidance | Mapping limitations between ICD revisions |
| SRC 08 | KRA system to system integration guidance | OSCU VSCU and integration certification process |
| SRC 09 | PPB official product registers | Registration verification source not a bulk interaction dataset license |
| SRC 10 | Safaricom Daraja developer portal | Official entry point for merchant integration documentation |
| SRC 11 | ODPC health data guidance register | Privacy review reference for health data processing |
| SRC 12 | ISMP error prone abbreviation list | Evidence for avoiding ambiguous prescription shorthand |
| SRC 13 | Current LlanPharm user discussion | Chain pilot independent offline SaaS Windows first web and deferred mobile scope; Kenya pilot/target market confirmed 1 December 2026 |
| SRC 14 | Kenya Law Pharmacy and Poisons Act, consolidated text dated 11 December 2023 | Professional registration/practice and premises source; verify subsequent amendments/applicability before live professional acceptance |
| SRC 15 | PPB Good Pharmacy Practice Standards publication, 11 November 2026 | Current published standards and practice-setting/qualification distinctions; no automatic encoding of all professional rules |
| SRC 16 | PPB implementation clarification, 19 October 2026 | Professional technologist practice within applicable legal scope and facility-dependent implementation; read alongside the standards |

### Verified source locations

SRC 01: E:\Documents\LlanPharm\LlanPharm-BRD-v1.0.pdf

SRC 02: E:\Documents\LlanPharm\LlanPharm-BRD-v1.1.pdf

Pasted discussion: C:\Users\PC\.codex\attachments\510bb8e7-40ca-441b-9576-604962826844\Pasted text.txt

SRC 03: https://github.com/LlanSys/starter-template

Clone setup: https://github.com/LlanSys/starter-template/blob/main/docs/development/starter-setup.md

Rename: https://github.com/LlanSys/starter-template/blob/main/docs/development/renaming-the-template.md

Downstream checklist: https://github.com/LlanSys/starter-template/blob/main/docs/development/downstream-configuration-checklist.md

Provider selection: https://github.com/LlanSys/starter-template/blob/main/docs/architecture/database-provider-selection.md

The upstream README blob reviewed was 7081bc0afea3beb6031d9930c4feb8e6688aa483. This is a file blob identifier not a repository commit. Record the actual cloned commit during Stage 1; no upstream commit has been pinned for this pack.

SRC 04: https://learn.microsoft.com/en-us/aspnet/core/blazor/progressive-web-app/?view=aspnetcore-10.0

Hosting: https://learn.microsoft.com/en-us/aspnet/core/blazor/hosting-models?view=aspnetcore-10.0

SRC 05: https://developer.mozilla.org/en-US/docs/Web/API/Storage_API/Storage_quotas_and_eviction_criteria

SRC 06: https://icd.who.int/docs/icd-api/APIDoc-Version2/

SRC 07: https://www.who.int/standards/classifications/frequently-asked-questions/icd-11-implementation

SRC 08: https://www.kra.go.ke/business/etims-electronic-tax-invoice-management-system/learn-about-etims/etims-system-to-system-integration

SRC 09: https://ppb.go.ke/products

SRC 10: https://developer.safaricom.co.ke/

SRC 11: https://www.odpc.go.ke/guidelines-2/

Health data guidance: https://www.odpc.go.ke/wp-content/uploads/2024/02/ODPC-Guidance-Note-on-Processing-of-Health-Data.pdf

SRC 12: https://www.ismp.org/system/files/resources/2024-04/ISMP_ErrorProneAbbreviation_List.pdf

SRC 14: [Pharmacy and Poisons Act - Kenya Law](https://kenyalaw.org/akn/ke/act/1956/17/eng%402023-12-11).

SRC 15: [PPB Good Pharmacy Practice Standards publication](https://web.pharmacyboardkenya.org/download/good-pharmacy-practice-standards/), including the downloadable signed 2026 standards.

SRC 16: [PPB implementation clarification](https://web.pharmacyboardkenya.org/ministry-clarifies-implementation-of-2026-good-pharmacy-practice-standards/).

M7 design, role/action matrix and remaining pilot review inputs: [professional branch authority](../development/professional-branch-authority.md). These sources inform a reviewable technical boundary; they do not constitute the actual pilot professional's sign-off or prove current personal/premises licence status.

## Corrections to earlier proposals

The pack does not assert that the three tier hierarchy is an official mandated PPB schema. It does not certify the BRD sample brands manufacturers strengths or pack sizes. It does not assume every medicine is VAT exempt all card terminals integrate identically or all C2B merchant arrangements expose identical capabilities.

ICD coding does not itself authorize diagnosis. A known ingredient and strength do not establish clinical substitutability. The basic dose times frequency times duration expression covers only suitable fixed regimens. OD is ambiguous and normalized instructions require review. Prescription labels cannot invent food or other clinical instructions.

Version 1.0 already mentions split tender. Version 1.1 expands it and also omits useful requirements; the documents must be reconciled rather than blindly replaced. Stock projections may be updated transactionally when the movement ledger remains authoritative. Cryptographic signatures and append only storage do not establish universal tamper proof behavior.

## Glossary

| Term | Meaning |
| --- | --- |
| BRS | Business Requirements Specification defining outcomes scope and business policy |
| SRS | Software Requirements Specification defining observable software obligations |
| ISD | Initial System Design in this pack |
| SaaS tenant | Customer organization workspace normally representing one pharmacy chain |
| Branch | Physical operating site within the tenant |
| Stock location | Defined place or custody status for stock within or between branches |
| Till | Enrolled checkout installation with its own local operational state |
| PWA | Progressive Web Application with installable and offline capabilities when implemented |
| FEFO | First expired first out among eligible stock |
| INN | International Nonproprietary Name for an active substance |
| SKU | Stock keeping unit used operationally for a product or pack |
| UoM | Unit of measure |
| LPO | Local purchase order |
| GRN | Goods received note |
| GRNI | Goods received not invoiced clearing |
| WAC | Weighted average cost |
| COGS | Cost of goods sold |
| PDQ | External card payment terminal in this product vocabulary |
| Tender | Method used to settle or allocate an invoice amount |
| Receipt allocation | Application of available received funds to an invoice |
| Stock grant | Exclusive bounded authority for a device to sell specified eligible stock |
| Epoch | Installation generation used to fence replaced or recovered devices |
| Inbox | Durable received operations awaiting or recording processing |
| Outbox | Durable work written with the business transaction for later delivery |
| Idempotency | Repeated request delivery produces one intended business effect |
| Fiscal acceptance | Outcome returned through the approved tax integration workflow |
| RPO | Recovery point objective describing permitted data loss window |
| RTO | Recovery time objective describing restoration time |
