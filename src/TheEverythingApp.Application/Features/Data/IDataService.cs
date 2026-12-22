using TheEverythingApp.Contracts.Features.Data;

namespace TheEverythingApp.Application.Features.Data;

public interface IDataService
{
	// All habits, with their entries from 'from' to 'to' (both included, null means no limit).
	Task<DataExport> ExportAsync(DateOnly? from, DateOnly? to);
	// Runs in one transaction: everything is imported, or nothing.
	Task<ImportResult> ImportAsync(ImportRequest request);
}
