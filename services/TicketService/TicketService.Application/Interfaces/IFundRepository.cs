using TicketService.Domain.Models;
using TicketService.Application.Common;
using Data.Mongo.Entities;

namespace TicketService.Application.Interfaces
{
    public interface IFundRepository
    {
        Task<PaginatedResponseDto<FundTransaction>> GetWithdrawalsWithFilterAsync(WithdrawalFilterModel filter);
    }
} 