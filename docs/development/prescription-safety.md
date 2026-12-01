# Prescription safety history and diagnosis provenance

M8.2b adds an online safety record to a prescription intake draft in Clinical Intake. Use synthetic records with the Kenya rehearsal profile. A safety record retains what was recorded and supports the later professional workflow. [Clinical intake](clinical-intake.md) · [Kenya rehearsal](professional-branch-authority.md#kenya-pilot-rehearsal-profile).

## Record and review

1. Open the correct intake draft and choose **Open safety record**. The panel shows the issue date, prescriber and source so staff can confirm the selected draft.
2. Choose **Unknown**, **No known allergies reported**, or **Allergies reported**. The last two require the history source. Reported allergies support up to ten substance and reaction pairs. A missing reaction appears as Unknown. The record captures the history for this encounter. A newly created draft starts at Unknown even when older drafts exist. The application keeps the prior draft-linked records for review across a patient merge.
3. If a staff member consulted a reference, record the specific scope, source and release, actual check time, and source validity end when available. Use UTC. The UI says that automated interaction checking is unavailable. Without a record, status is Not checked. Without a source validity end, freshness is Unknown. At or after the stated end, the record is Stale. A manual entry within its stated validity describes only that reference and recorded scope. Review changes in medicines or patient history before relying on prior observations.
4. Optionally search the installed ICD-10 or ICD-11 catalogue and select the documented diagnosis. Record whether the prescriber stated it as suspected or confirmed and the evidence reference. A patient-reported concern is a separate optional field. Each revision keeps the code, system, release, display, catalogue source, approval reference, prescriber reference and author. An empty catalogue returns no codes and allows other safety fields to be saved.
5. Save a revision. Reload the latest record after a concurrent change and reapply any intended changes. Earlier revisions are retained, including their original claims and diagnosis snapshot. The history evaluates interaction freshness at read time.

## Scope and storage

Clinical View, Clinical Intake and Clinical Safety are separate permissions. Every operation also requires current MFA, an active human, and Professional duty at the active branch that owns the requested intake. Search terms are posted to the local API and bypass application result caching. Clinical request bodies stay out of debug body logs. The safety panel and API serve the connected portal. The stock journal and till downloads carry no safety or diagnosis data.

Operations retains a small encrypted snapshot per revision with an actor, operation ID, intake link and revision number. Encryption binds the payload to its tenant and revision record through the Data Protection key ring. A tenant/intake foreign key and a version check under the Operations transaction lock preserve scope and prevent competing writes from becoming the same revision. An exact same-operation retry returns the original revision. A changed or older draft edit requires a new operation and the expected latest revision.

The data stays attached to the original intake through identity merges. Cross-encounter aggregation of allergy assertions and conflict resolution after merges need a separately reviewed sharing and clinical workflow. Keep revision retention and key recovery in the real pilot acceptance plan. [ODPC health data guidance](https://www.odpc.go.ke/wp-content/uploads/2024/02/ODPC-Guidance-Note-on-Processing-of-Health-Data.pdf#page=14).

## Approved diagnosis data

The server reads entries from the existing configuration pipeline under **ClinicalDiagnosisCatalog:Entries**. The default catalogue is empty. Restart the API after installing a reviewed revision of the catalogue. Select a reviewed, authorised release and retain its source and approval reference. Search is local by code prefix and display text. The patient, prescriber, and search query are not sent to a classification provider. Every saved key is checked against the enabled catalogue and the authoritative display/version is copied to that revision.

The following example is for a disposable environment. These entries are fictional and exercise the screens. They carry no clinical coding meaning.

```json
{
  "ClinicalDiagnosisCatalog": {
    "Entries": [
      {
        "Key": "DEMO-10",
        "System": "ICD-10",
        "Release": "Fictional rehearsal release",
        "Code": "DEMO-10",
        "Display": "Fictional rehearsal entry",
        "Source": "Synthetic QA catalogue",
        "ApprovalReference": "DEMO-REHEARSAL-ONLY"
      }
    ]
  }
}
```

The configuration requires unique keys and bounded source entries. Replace the rehearsal catalogue with approved data before live use. WHO publishes ICD release documentation, local deployment options, and licence and attribution terms. Confirm the applicable source, release, rights and stewardship under DEC 08. Revisions preserve their original supplied release across configuration changes. Current selection always uses the installed approved catalogue. [WHO ICD catalogue and API](https://icd.who.int/icdapi) · [WHO licensing terms](https://www.who.int/about/policies/publishing/copyright).

## Acceptance boundary

The engineering checks cover explicit unknown/absent statuses, manually recorded source expiry, preserved diagnostic release and certainty, rejected unapproved keys, encryption and read denial, live MFA and branch duty, replay and competing revisions. An approved interaction data source and any automated patient-specific checker remain DEC 08 and later professional acceptance work. Prescription release remains M8.4. A live Kenya pilot also requires the M7.2 review.

## Migrations and local results

The [Operations migration](../../src/Backend/Persistence/LP.Persistence/Features/Operations/Migrations/PostgreSql/20261201120943_PrescriptionSafety.cs) creates versioned safety records and scoped indexes. The [IAM migration](../../src/Backend/Persistence/LP.Persistence/Features/IAM/Migrations/PostgreSql/20261201121003_PrescriptionSafety.cs) adds the clinical.safety permission and action reference. The [ControlPlane migration](../../src/Backend/Persistence/LP.Persistence/Features/ControlPlane/Migrations/PostgreSql/20261201121017_PrescriptionSafety.cs) adds its catalogue entry. The upgrade paths are additive. Reverting the Operations migration removes the safety history table.

Locally verified on 1 December 2026. The Release build, 343 unit tests, 72 architecture tests and eight scoped PostgreSQL/API cases passed. The scoped run included both safety cases, both existing evidence and intake case pairs, and fresh and upgrade migration verification. Inputs and catalogue entries were synthetic. A human-operated browser walkthrough, actual licensed source configuration and real professional review remain separate acceptance work.

Local TRX files are under tmp/verification/prescription-safety. Build and test logs are tmp/prescription-safety-*.log. Migrations ran on disposable PostgreSQL. [Delivery checklist](../planning/09-Delivery-and-Decisions.md#m8-delivery-slices).
