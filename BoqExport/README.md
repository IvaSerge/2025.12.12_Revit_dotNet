# Overview

BoqExport builds a Bill of Quantities from the active Revit model and saves it as Excel and PDF.

The script takes only elements that belong to the BOQ phase you enter. Quantities are grouped (counts or lengths), cable lengths get the spare you set, and the result is written into the standard BOQ template: cover, sheet list, materials, and cable journal.

Excel must be installed. The last window values are remembered for the next run.

# Inputs

## Main script window

| Field | What it is |
|---|---|
| **Save to** | Folder for the Excel and PDF files. Use Browse or type a path. The folder must already exist. |
| **BOQ Number** | Document number. Goes on the cover and into the file names. |
| **BOQ Revision** | Revision printed on the cover and in the file names (for example `0`, `A`, `1`). |
| **Revit Revision Seq. Number** | Sequence number of the Revit revision (not the revision letter on the sheet). Used for the cover (date, description, issued by) and for the list of sheets that carry that revision. |
| **Revit BOQ Phase Parameter value** | Phase / scope to export (for example `LP5`). Only elements with this value are included. |
| **Set cable spare** | Extra cable length in percent (for example `10` means +10%). Applied to circuit lengths in materials and in the cable journal. |

OK starts the export and stores the values. Cancel closes the window without exporting.

## Inputs in Revit model

The model must have a **revision** whose sequence number matches the window, and **project information**:

- `TSLA_Shop`
- `TSLA_ProjectDiscipline`
- project address and status

These fill the cover page.

The script collects instances whose **BOQ Phase** or **TSLA_SCOPE_ID** equals the phase from the window.

Categories included:

- Electrical equipment and fixtures
- Data devices
- Lighting fixtures and devices
- Generic models
- Nurse call and fire alarm devices
- Cable trays and cable tray fittings
- Ducts and duct fittings
- Conduits and conduit fittings
- Electrical circuits (cable quantities and cable journal)

What the script reads on those elements:

- **Description** (and Model for cable trays) — grouping name. Empty description on electrical types stops the run.
- **Manufacturer** — product reference.
- **Type comments** — splits conduits, ducts, and their fittings into sub-sections (for example busbar vs trunk). Empty comments go to **Other**.
- Size / length parameters — counts, diameters, and lengths in metres (rounded up).
- **Cable Description** on a circuit — used instead of the standard wire type when filled.

Extra materials the script adds itself:

- Two Cat 6A shielded jacks per data circuit.
- One patch cable per device whose description contains “access point”.
- Hard-wired connection devices are counted once per matching electrical circuit.

Sheets on the cover list are those that have the chosen revision applied.

# Output results

Two files in the folder you chose:

- `{BOQ Number}_XLSX[{Revision}] - BOQ_{Phase}.xlsx`
- `{BOQ Number}[{Revision}] - BOQ_{Phase}.pdf`

Example: `BOQ_XLSX[0] - BOQ_LP5.xlsx` and `BOQ[0] - BOQ_LP5.pdf`.

Existing files with the same names are overwritten. Excel and PDF open when the run finishes.

Workbook tabs:

| Tab | Content |
|---|---|
| **Cover** | Project, shop, BOQ number, revision date / number / description / issued by. |
| **Sheets** | Sheet number, name, and revision on sheet, for sheets that include the chosen revision. |
| **Materials** | Grouped BOQ: description, count or length, product reference, change number (phase), comments. One block per category or sub-category. Cable lengths include spare. |
| **Cables** | Cable journal by panel: circuit, load name, wire, length with spare, DCN, comments. |

If nothing in the model has the given phase, the script stops and does not write files.
