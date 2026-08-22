namespace WMS.Practice.Application.Queries.StorageQueries.Locations
{
    public class GetAllLocationQueryHandler : IRequestHandler<GetAllLocationQuery, QueryResult<LocationDTO>>
    {
        private readonly ILocationRepository _locationRepository;
        private readonly IWarehouseRepository _warehouseRepository;
        private readonly IMapper _mapper;

        public GetAllLocationQueryHandler(ILocationRepository locationRepository, IWarehouseRepository warehouseRepository, IMapper mapper)
        {
            _locationRepository = locationRepository;
            _warehouseRepository = warehouseRepository;
            _mapper = mapper;
        }


        public async Task<QueryResult<LocationDTO>> Handle(GetAllLocationQuery request, CancellationToken cancellationToken)
        {
            var locationsQuery = _locationRepository.QueryLocations()
                                                      .OrderBy(l => l.LocationId);

            var totalItems = await locationsQuery.CountAsync(cancellationToken);

            // Skip the locations on the previous page (Page is sent from Request)
            var skip = (request.Page - 1) * request.ItemsPerPage;

            // Find locations should be included in current page
            var pagedLocations = await locationsQuery.Skip(skip)
                                                       .Take(request.ItemsPerPage)
                                                       .ToListAsync(cancellationToken);

            var locationDTOs = _mapper.Map<List<LocationDTO>>(pagedLocations);
            await EnrichNameForLocationDTOsAsync(locationDTOs);

            return new QueryResult<LocationDTO>(results: locationDTOs,
                                                totalItems: totalItems);
        }

        private async Task EnrichNameForLocationDTOsAsync(List<LocationDTO> locationDTOs)
        {
            const string defaultWarehouseName = "None";
            foreach (var locationDTO in locationDTOs)
            {
                if (string.IsNullOrWhiteSpace(locationDTO.WarehouseId))
                    continue;

                var warehouseName = await _warehouseRepository.GetWarehouseNameByIdAsync(locationDTO.WarehouseId) ?? defaultWarehouseName;
                locationDTO.UpdateWarehouseName(warehouseName);
            }
        }
    }
}
