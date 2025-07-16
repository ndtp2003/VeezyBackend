using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;
using TicketService.Domain.Models;

namespace TicketService.Application.Interfaces
{

    public interface IVnPayService
    {
        string CreatePaymentUrlAsync(PaymentInformationModel model, HttpContext context);
        Task<string> CreatePaymentVnPayAsync(string orderId, HttpContext context);
        PaymentResponseModel ExecutePaymentAsync(IQueryCollection collections);
    }
}