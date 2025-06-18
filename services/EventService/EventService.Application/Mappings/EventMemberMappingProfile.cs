using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Data.Mongo.Entities;
using EventService.Application.DTOs.Responses;
using SharedPref.Enums;

namespace EventService.Application.Mappings
{
    public class EventMemberMappingProfile
    {
        public static EventManagerResponseDto MapToEventManagerResponseDto(EventManager em, User user, Account account)
        {
            return new EventManagerResponseDto
            {
                EMId = em.EMId,
                EventId = em.EventId,
                AccountId = em.AccountId,
                FullName = user.FullName,
                Role = account.Role,
                Permisson = em.Permisson,
                AddedBy = em.AddedBy,
                AddedAt = em.AddedAt
            };
        }

        public static EventCollaboratorResponseDto MapToEventCollaboratorResponseDto(EventCollaborator ec, User user, Account account)
        {
            return new EventCollaboratorResponseDto
            {
                ECId = ec.ECId,
                EventId = ec.EventId?.FirstOrDefault() ?? string.Empty,
                AccountId = ec.AccountId,
                FullName = user.FullName,
                Role = Role.Collaborator,
                AddedBy = ec.AddedBy,
                AddedAt = ec.AddedAt
            };
        }
    }

}
