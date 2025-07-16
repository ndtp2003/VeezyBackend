using AutoMapper;
using Data.Mongo;
using Data.Mongo.Entities;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using SharedPref.Enums;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;

namespace TicketService.Infrastructure.Services;

/// <summary>
/// Service để manage background job logging và tracking
/// </summary>
public class BackgroundJobService : IBackgroundJobService
{
    private readonly MongoDbContext _mongoContext;
    private readonly IMongoCollection<BackgroundJob> _backgroundJobs;
    private readonly IMapper _mapper;
    private readonly ILogger<BackgroundJobService> _logger;
    private readonly string _serverInstance;

    public BackgroundJobService(
        MongoDbContext mongoContext,
        IMapper mapper,
        ILogger<BackgroundJobService> logger)
    {
        _mongoContext = mongoContext;
        _backgroundJobs = mongoContext.GetCollection<BackgroundJob>("BackgroundJobs");
        _mapper = mapper;
        _logger = logger;
        _serverInstance = Environment.MachineName; // Lấy tên machine
    }

    public async Task<Guid> LogJobStartAsync(string jobName, string description, BackgroundJobType jobType = BackgroundJobType.Scheduled, string? triggeredBy = null)
    {
        try
        {
            var job = new BackgroundJob
            {
                JobId = Guid.NewGuid(),
                JobName = jobName,
                JobType = jobType,
                Description = description,
                Status = BackgroundJobStatus.Running,
                StartedAt = DateTime.UtcNow,
                TriggeredBy = triggeredBy ?? "System",
                ServerInstance = _serverInstance,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _backgroundJobs.InsertOneAsync(job);

            _logger.LogDebug("Started background job {JobName} with ID {JobId}", jobName, job.JobId);

            return job.JobId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to log job start for {JobName}", jobName);
            return Guid.Empty; // Return empty GUID if logging fails
        }
    }

    public async Task<bool> LogJobCompletedAsync(Guid jobId, bool success, string? result = null, int? processedCount = null)
    {
        if (jobId == Guid.Empty) return false;

        try
        {
            var job = await _backgroundJobs.Find(j => j.JobId == jobId).FirstOrDefaultAsync();
            if (job == null)
            {
                _logger.LogWarning("Background job {JobId} not found for completion logging", jobId);
                return false;
            }

            job.MarkAsCompleted(success, result, processedCount);

            var update = Builders<BackgroundJob>.Update
                .Set(j => j.Status, job.Status)
                .Set(j => j.CompletedAt, job.CompletedAt)
                .Set(j => j.Duration, job.Duration)
                .Set(j => j.Result, job.Result)
                .Set(j => j.ProcessedCount, job.ProcessedCount)
                .Set(j => j.UpdatedAt, job.UpdatedAt);

            var updateResult = await _backgroundJobs.UpdateOneAsync(j => j.JobId == jobId, update);

            _logger.LogDebug("Completed background job {JobId} with status {Status}", jobId, job.Status);

            return updateResult.ModifiedCount > 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to log job completion for {JobId}", jobId);
            return false;
        }
    }

    public async Task<bool> LogJobFailedAsync(Guid jobId, string errorMessage, int? errorCount = null)
    {
        if (jobId == Guid.Empty) return false;

        try
        {
            var job = await _backgroundJobs.Find(j => j.JobId == jobId).FirstOrDefaultAsync();
            if (job == null)
            {
                _logger.LogWarning("Background job {JobId} not found for failure logging", jobId);
                return false;
            }

            job.MarkAsFailed(errorMessage, errorCount);

            var update = Builders<BackgroundJob>.Update
                .Set(j => j.Status, job.Status)
                .Set(j => j.CompletedAt, job.CompletedAt)
                .Set(j => j.Duration, job.Duration)
                .Set(j => j.Result, job.Result)
                .Set(j => j.ErrorCount, job.ErrorCount)
                .Set(j => j.UpdatedAt, job.UpdatedAt);

            var updateResult = await _backgroundJobs.UpdateOneAsync(j => j.JobId == jobId, update);

            _logger.LogWarning("Failed background job {JobId}: {ErrorMessage}", jobId, errorMessage);

            return updateResult.ModifiedCount > 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to log job failure for {JobId}", jobId);
            return false;
        }
    }

    public async Task<bool> UpdateJobProgressAsync(Guid jobId, int processedCount, string? statusMessage = null)
    {
        if (jobId == Guid.Empty) return false;

        try
        {
            var update = Builders<BackgroundJob>.Update
                .Set(j => j.ProcessedCount, processedCount)
                .Set(j => j.UpdatedAt, DateTime.UtcNow);

            if (!string.IsNullOrEmpty(statusMessage))
            {
                update = update.Set(j => j.Result, statusMessage);
            }

            var updateResult = await _backgroundJobs.UpdateOneAsync(j => j.JobId == jobId, update);

            return updateResult.ModifiedCount > 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update job progress for {JobId}", jobId);
            return false;
        }
    }

    public async Task<ApiResponse<PaginatedResponseDto<BackgroundJobResponse>>> GetJobsAsync(
        int pageNumber = 1, 
        int pageSize = 20, 
        string? jobName = null, 
        BackgroundJobStatus? status = null, 
        DateTime? fromDate = null, 
        DateTime? toDate = null)
    {
        try
        {
            var filterBuilder = Builders<BackgroundJob>.Filter;
            var filter = filterBuilder.Empty;

            // Apply filters
            if (!string.IsNullOrEmpty(jobName))
                filter &= filterBuilder.Regex(j => j.JobName, new MongoDB.Bson.BsonRegularExpression(jobName, "i"));

            if (status.HasValue)
                filter &= filterBuilder.Eq(j => j.Status, status.Value);

            if (fromDate.HasValue)
                filter &= filterBuilder.Gte(j => j.StartedAt, fromDate.Value);

            if (toDate.HasValue)
                filter &= filterBuilder.Lte(j => j.StartedAt, toDate.Value.AddDays(1)); // Include whole day

            // Get total count
            var totalCount = (int)await _backgroundJobs.CountDocumentsAsync(filter);

            // Get jobs with pagination, sorted by most recent first
            var jobs = await _backgroundJobs
                .Find(filter)
                .Sort(Builders<BackgroundJob>.Sort.Descending(j => j.StartedAt))
                .Skip((pageNumber - 1) * pageSize)
                .Limit(pageSize)
                .ToListAsync();

            var jobResponses = _mapper.Map<List<BackgroundJobResponse>>(jobs);

            var response = new PaginatedResponseDto<BackgroundJobResponse>(
                jobResponses,
                pageNumber,
                pageSize,
                totalCount
            );

            return ApiResponse<PaginatedResponseDto<BackgroundJobResponse>>.Succeed(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get background jobs");
            return ApiResponse<PaginatedResponseDto<BackgroundJobResponse>>.Fail("Failed to get background jobs");
        }
    }

    public async Task<ApiResponse<BackgroundJobResponse>> GetJobByIdAsync(Guid jobId)
    {
        try
        {
            var job = await _backgroundJobs.Find(j => j.JobId == jobId).FirstOrDefaultAsync();
            if (job == null)
            {
                return ApiResponse<BackgroundJobResponse>.Fail("Background job not found");
            }

            var response = _mapper.Map<BackgroundJobResponse>(job);
            return ApiResponse<BackgroundJobResponse>.Succeed(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get background job {JobId}", jobId);
            return ApiResponse<BackgroundJobResponse>.Fail("Failed to get background job");
        }
    }

    public async Task<int> CleanupOldJobLogsAsync(int keepDays = 30)
    {
        try
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-keepDays);
            
            var filter = Builders<BackgroundJob>.Filter.And(
                Builders<BackgroundJob>.Filter.Lt(j => j.StartedAt, cutoffDate),
                Builders<BackgroundJob>.Filter.In(j => j.Status, new[] { BackgroundJobStatus.Completed, BackgroundJobStatus.Failed })
            );

            var deleteResult = await _backgroundJobs.DeleteManyAsync(filter);

            _logger.LogInformation("Cleaned up {DeletedCount} old background job logs older than {CutoffDate}", 
                deleteResult.DeletedCount, cutoffDate);

            return (int)deleteResult.DeletedCount;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cleanup old background job logs");
            return 0;
        }
    }
} 