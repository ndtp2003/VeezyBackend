using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;
using TicketService.Domain.Interfaces;
using TicketService.Domain.Models;

namespace TicketService.Infrastructure.Services;

public class VnPayService : IVnPayService
{
    private readonly IVnPayRepository _vnPayRepository;
    private readonly IOrderRepository _orderRepository;
    public VnPayService(IVnPayRepository vnPayRepository, IOrderRepository orderRepository)
    {
        _vnPayRepository = vnPayRepository;
        _orderRepository = orderRepository;
    }
    public string CreatePaymentUrlAsync(PaymentInformationModel model, HttpContext context)
    {
        var paymentUrl = _vnPayRepository.CreatePaymentUrl(model, context);
        return paymentUrl;
    }

    public string CreatePaymentVnPayAsync(string orderId, HttpContext context)
    {
        var order = _orderRepository.GetByIdAsync(orderId).Result;
        if (order == null)
            return "Order not found";
        if (order.HoldUntil < DateTime.UtcNow)
        {
            return "Over time to checkout. Please create new Order";
        }
        var model = new PaymentInformationModel
        {
            OrderType = "250000",
            Amount = Double.Parse(order.TotalAmount.ToString()),
            OrderDescription = order.OrderId,
            Name = "VnPay"
        };

        var paymentUrl = _vnPayRepository.CreatePaymentVnPay(model, context);
        return paymentUrl;
    }

/*    private string GenerateRandomAlphaNumeric(int length)
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        var random = new Random();
        return new string(Enumerable.Repeat(chars, length)
            .Select(s => s[random.Next(s.Length)]).ToArray());
    }

    private string GenerateOrderCode()
    {
        string prefix = "OI";
        string datePart = DateTime.UtcNow.ToString("yyMMdd");
        string randomPart = GenerateRandomAlphaNumeric(8);
        return prefix + datePart + randomPart;
    }*/

    public PaymentResponseModel ExecutePaymentAsync(IQueryCollection collections)
    {
        var response = _vnPayRepository.PaymentExecute(collections);
        return response;
    }
}
