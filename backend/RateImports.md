# Draft rate imports

Internal users with `rates.manage` can send a multipart file, productVersionId, effectiveFrom and optional exclusive effectiveTo to POST `/api/rate-imports/preview`. POST `/api/rate-imports` validates the file again before appending a draft. GET `/api/rate-imports` returns version summaries. Neither operation publishes rates.

Use fictional CSV or a single worksheet XLSX without formulas, with the following header and example rows.

```csv
Cover,Age,Smoker,SecondAge,SecondSmoker,TermYears,BenefitCode,CoverBand,AnnualRate
Single,35,false,,,20,Life,A,1.25
Joint,35,false,35,true,20,Life,A,2.75
```

The examples illustrate layout only. Supply every combination allowed by the chosen product version, including each smoker status, entry age, valid term, benefit and band. Joint pairs are unordered. Use decimal points for annual rates. For high precision Excel values, use text cells to avoid Excel numeric rounding.

## Technical limits

Set positive integer values under the `RateImports` configuration section. Environment variables use the `RateImports__` prefix. Defaults apply when omitted.

| Setting | Default | Purpose |
| --- | ---: | --- |
| MaxFileBytes | 67108864 | Uploaded file bytes after HTTP form binding |
| MaxExcelFileBytes | 5242880 | Additional XLSX upload cap |
| MaxExcelRows | 50000 | Additional XLSX grid and row cap |
| MaxWorkbookBytes | 33554432 | Total declared uncompressed XLSX entry bytes before workbook loading |
| MaxRows | 500000 | Generated rate keys and uploaded data rows |
| MaxErrors | 100 | Validation diagnostics returned per request |

The single-band demo requires 440,481 rows. Use CSV for this grid. The HTTP request limit is 65 MiB including multipart framing. XLSX is intended for smaller grids because workbooks load into memory. Large products can exceed the grid limit before parsing begins. Narrow the synthetic example or size the worker and limits together. HTTP server request limits still apply.
