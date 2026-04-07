using AutoMapper;
using OrderManagement.Application.Features.Orders.Dtos;
using OrderManagement.Application.Features.Products.Dtos;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Common.Mappings;

public sealed class OrderMappingProfile : Profile
{
    public OrderMappingProfile()
    {
        CreateMap<Address, AddressDto>();

        CreateMap<OrderItem, OrderItemDto>()
            .ForMember(destination => destination.LineTotal, options => options.MapFrom(source => source.LineTotal));

        CreateMap<OrderStatusHistory, OrderStatusHistoryDto>()
            .ForMember(destination => destination.Status, options => options.MapFrom(source => source.Status.ToString()));

        CreateMap<Order, OrderDto>()
            .ForMember(destination => destination.Status, options => options.MapFrom(source => source.Status.ToString()));

        CreateMap<Order, CustomerOrderListItemDto>()
            .ForMember(destination => destination.Status, options => options.MapFrom(source => source.Status.ToString()));

        CreateMap<Order, OrderStatusDto>()
            .ForMember(destination => destination.OrderId, options => options.MapFrom(source => source.Id))
            .ForMember(destination => destination.Status, options => options.MapFrom(source => source.Status.ToString()))
            .ForMember(destination => destination.UpdatedAtUtc, options => options.MapFrom(source => source.UpdatedAtUtc));

        CreateMap<Order, OrderDetailsDto>()
            .ForMember(destination => destination.Status, options => options.MapFrom(source => source.Status.ToString()))
            .ForMember(destination => destination.InventoryStatus, options => options.Ignore())
            .ForMember(destination => destination.PaymentStatus, options => options.Ignore())
            .ForMember(destination => destination.ShippingStatus, options => options.Ignore())
            .ForMember(destination => destination.Items, options => options.MapFrom(source => source.Items))
            .ForMember(destination => destination.History, options => options.MapFrom(source => source.StatusHistory));

        CreateMap<ProductReadModel, ProductDto>();
    }
}
