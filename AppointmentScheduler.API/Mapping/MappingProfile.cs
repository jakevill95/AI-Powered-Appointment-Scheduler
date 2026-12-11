using AutoMapper;
using AppointmentScheduler.API.Models;
using AppointmentScheduler.API.DTOs;

namespace AppointmentScheduler.API.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Provider mappings
        CreateMap<ProviderRequest, Provider>();

        // Appointment type mappings
        CreateMap<AppointmentTypeRequest, AppointmentType>();

        // Provider schedule mappings
        CreateMap<ProviderScheduleRequest, ProviderSchedule>();

        // Appointment mappings
        CreateMap<AppointmentRequest, Appointment>();

        CreateMap<UpdateAppointmentRequest, Appointment>();
    }
}