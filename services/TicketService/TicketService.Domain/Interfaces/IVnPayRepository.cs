using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TicketService.Domain.Models;

namespace TicketService.Domain.Interfaces;

public interface IVnPayRepository
{
    string CreatePaymentUrl(PaymentInformationModel model, HttpContext context);
    string CreatePaymentVnPay(PaymentInformationModel model, HttpContext context);
    PaymentResponseModel PaymentExecute(IQueryCollection collections);
}
