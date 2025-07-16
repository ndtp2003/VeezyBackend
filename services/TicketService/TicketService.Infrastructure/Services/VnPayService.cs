using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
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
    private readonly ILogger<VnPayService> _logger;

    public VnPayService(
        IVnPayRepository vnPayRepository, 
        IOrderRepository orderRepository,
        ILogger<VnPayService> logger)
    {
        _vnPayRepository = vnPayRepository;
        _orderRepository = orderRepository;
        _logger = logger;
    }

    public string CreatePaymentUrlAsync(PaymentInformationModel model, HttpContext context)
    {
        var paymentUrl = _vnPayRepository.CreatePaymentUrl(model, context);
        return paymentUrl;
    }

    public async Task<string> CreatePaymentVnPayAsync(string orderId, HttpContext context)
    {
        try
        {
            _logger.LogInformation("Creating VNPay payment link for order {OrderId}", orderId);

            // Get order details
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null)
            {
                _logger.LogWarning("Order {OrderId} not found when creating payment link", orderId);
                return "Order not found";
            }

            // Check if order hasn't expired yet
            if (order.HoldUntil < DateTime.UtcNow)
            {
                _logger.LogWarning("Order {OrderId} has expired. HoldUntil: {HoldUntil}, CurrentTime: {CurrentTime}", 
                    orderId, order.HoldUntil, DateTime.UtcNow);
                return "Over time to checkout. Please create new Order";
            }

            // ✅ EXTEND HOLDUNTIL SOLUTION: Sync với VNPay timeout (15 phút)
            var oldHoldUntil = order.HoldUntil;
            order.HoldUntil = DateTime.UtcNow.AddMinutes(15);
            order.UpdatedAt = DateTime.UtcNow;

            // Update order với extended time
            var updatedOrder = await _orderRepository.UpdateAsync(order);
            if (updatedOrder == null)
            {
                _logger.LogError("Failed to update order {OrderId} with extended HoldUntil", orderId);
                return "Failed to update order. Please try again.";
            }

            _logger.LogInformation("Extended order {OrderId} HoldUntil from {OldHoldUntil} to {NewHoldUntil}", 
                orderId, oldHoldUntil, order.HoldUntil);

            // Create VNPay payment model
            var model = new PaymentInformationModel
            {
                OrderType = "250000",
                Amount = Double.Parse(order.TotalAmount.ToString()),
                OrderDescription = order.OrderId,
                Name = "VnPay"
            };

            // Generate VNPay payment URL
            var paymentUrl = _vnPayRepository.CreatePaymentVnPay(model, context);
            
            _logger.LogInformation("Successfully created VNPay payment link for order {OrderId}. " +
                "Amount: {Amount}, Extended HoldUntil: {HoldUntil}", 
                orderId, order.TotalAmount, order.HoldUntil);

            return paymentUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating VNPay payment link for order {OrderId}", orderId);
            return $"Error creating payment link: {ex.Message}";
        }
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
