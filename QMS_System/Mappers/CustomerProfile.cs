using AutoMapper;
using QMS_System.Models;
using QMS_System.ViewModels.Customer;

namespace QMS_System.Mappers
{
    public class CustomerProfile : Profile
    {
        public CustomerProfile()
        {
            CreateMap<Customer, CustomerResponse>();
        }
    }
}
