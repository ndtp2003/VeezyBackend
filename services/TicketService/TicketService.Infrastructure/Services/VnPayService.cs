using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TicketService.Application.Interfaces;
using TicketService.Domain.Interfaces;
using TicketService.Domain.Models;

namespace TicketService.Infrastructure.Services;

public class VnPayService : IVnPayService
{
    private readonly IVnPayRepository _vnPayRepository;
    public VnPayService(IVnPayRepository vnPayRepository)
    {
        _vnPayRepository = vnPayRepository;
    }
    public string CreatePaymentUrlAsync(PaymentInformationModel model, HttpContext context)
    {
        var paymentUrl = _vnPayRepository.CreatePaymentUrl(model, context);
        return paymentUrl;
    }

    public PaymentResponseModel ExecutePaymentAsync(IQueryCollection collections)
    {
        var response = _vnPayRepository.PaymentExecute(collections);
        return response;
    }
}
