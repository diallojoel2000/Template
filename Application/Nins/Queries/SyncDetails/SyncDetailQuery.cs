using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.Common.Models.Nin;
using Dapper;
using Domain.Entities;
using System.Data;


namespace Application.Nins.Queries;
public record SyncDetailQuery : IRequest<CustomerVm>
{
    public string Nin { get; init; } = null!;
    public string ValidationCode { get; init; } = null!;
    public string AccountNumber { get; init; } = null!;
}

internal class SyncDetailCommandHandler : IRequestHandler<SyncDetailQuery, CustomerVm>
{
    private readonly IDbConnection _sybaseDbContext;
    private readonly INinService _ninService;
    private readonly IApplicationDbContext _context;
    private readonly IMapper _mapper;
    public SyncDetailCommandHandler(INinService ninService, IDbConnection sybaseDbContext, IApplicationDbContext context, IMapper mapper)
    {
        _ninService = ninService;
        _sybaseDbContext = sybaseDbContext;
        _context = context;
        _mapper = mapper;
    }
    //public async Task<CustomerVm> Handle(SyncDetailQuery request, CancellationToken cancellationToken)
    //{
    //    string sql = "SELECT * FROM MyTable where Acct_no = @AccountNumber and ID_Number = @Nin";
    //    var kyc = await _sybaseDbContext.QueryFirstOrDefaultAsync<CustomerKyc>(sql, request);
    //    if(kyc ==null)
    //    {
    //        throw new ValidationException("KYC not found for the provided NIN and Account Number.");
    //    }

    //    //Check if KYC already exists
    //    var customer = await _context.Customers.FirstOrDefaultAsync(m => m.Nin == request.Nin);
    //    if (customer == null)
    //    {
    //        var citizenInfo = await _ninService.GetDetails(request.Nin, request.ValidationCode);
    //        customer = new Customer
    //        {
    //            Nin = request.Nin,
    //            FirstName = citizenInfo.FirstName,
    //            Photo = Convert.FromBase64String(citizenInfo.Photo),
    //        };

    //        _context.Customers.Add(customer);
    //        await _context.SaveChangesAsync(cancellationToken);
    //    }

    //    kyc.first_name = customer.FirstName;
    //    kyc.last_name = customer.LastName;
    //    kyc.sex = customer.Gender;
    //    kyc.Date_of_birth = customer.DateOfBirth;
    //    kyc.Mobile_No = customer.PhoneNumber;
    //    kyc.Nationality = customer.NationalityId;
    //    kyc.ID_Type = customer.IDType;
    //    kyc.home_address = customer.PermernentResidentialAddress;

    //    var updateSql = @"Update MyTable set 
    //                        first_name = @first_name,
    //                        last_name = @last_name,
    //                        sex = @sex,
    //                        Date_of_birth = @Date_of_birth,
    //                        Mobile_No = @Mobile_No,
    //                        Nationality = @Nationality,
    //                        ID_Type = @ID_Type,
    //                        home_address = @home_address
    //                    where Acct_no = @AccountNumber and ID_Number = @Nin";
    //    await _sybaseDbContext.ExecuteAsync(updateSql, kyc);

    //    return _mapper.Map<CustomerVm>(customer);
    //}

    public async Task<CustomerVm> Handle(SyncDetailQuery request, CancellationToken cancellationToken)
    {
        var base64 = "/9j/4AAQSkZJRgABAQEAYABgAAD/2wBDAAgGBgcGBQgHBwcJCQgKDBQNDAsLDBkSEw8UHRofHh0aHBwgJC4nICIsIxwcKDcpLDAxNDQ0Hyc5PTgyPC4zNDL/2wBDAQkJCQwLDBgNDRgyIRwhMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjL/wAARCADwALQDASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwDxzrSZNFGDUDFJpBj0oIooAXrSUtJQAopd3GKbij8aAFzQDikooADmjNFGBQAZJpc0mO9FACnBpKMCigA6GnZ/Gm0fSgB2abmkpccdaAClz9KTvRQAUUUUAFH0oooAU0hzRS5oATrQKM0UAHNJzS8Uc0AFFA96KACg0nNLQAUdaWkoAPrRRmigAoopKAClxRR2oAMUD0o5zQaACilx70UAJRQelHagAGaCaM0UAFFFFABRRxiigApPpSiigBMGlo70UAFBoooAKKKTFAC0UUlAC0UdqPwoASloooAT8aKKKAHUmRRmjmgAopKWgAo5opKACloxxRQAUdaOaMUAA4ooooAKKKTNAC0cUUUAFFFFABzS9KTmjmgAowaKKADFFGDRQAv4UUhooAKKXNJQAUcUUUAFGKOtBoAKKKKADjtRR2ooAKKKPwoAKKKKACjvRRQAYoxRkmigAoooxigA4oowPWigApKWigAooooAKB70UUAFFJRQAtFBNFACgZ7UnSjmjrQAUUUH2oAKXjFJRQAZoowKTmgBaTNHNLQAlHNL0pM0ALRS5ooASiiigAoyaKPegA70dO9GaKACiiigAo4oooAMe9FFFABRxRRQAdaOaKKACijmjigAooooAKOaKKADmiiigA/GlzSUUAFGKKPpQAUdqKKACiijtQAUdsUUlAC80Cjt1ooAKMUUlAC8UcGiigA9qMUY96DQAfzpeSKTt0ooAOtGKOlGaAF/A0UmaKACiijFAAaOKKKAE5paKKACiiigAo/Ck5peaACko70tABRiijmgAooooAM5ooxRzQAUHpRSUALRRRQAlFLRQAUUUUAFGaO2KKADNFA60px2oAMikzRRQAdKOKKM0AFHFFBIoAKKPwooAKKKKADNHeg+1JQAuKOKKKACg0UUAHFFFFAARQKKKAA0UUUAFFFFABRR0ooAKOaKKAAfSiiigAoo78UUAAoooxQAZooooASloooAKKKKAFwKKTmigAo5oo5oAKMUUUAJS0ZooAKKKB70AAooo7YoAKKKKADntRRzSc0ALzRzRRQAUUdaTFAC0UUlAC4GaOlFJQAvNFFFABRRRQAUUcUUAJ+FLSZpaAEpaMUnFAC0lLRQAZo6UlKPegAopMUtACd6X2pPwpaAEpaSloAKKKKACjGaOKKACiiigAxRxRRQAZoPWjpRQAUUUlAC0cYoo5oAKKMcUUAFFFH4UAFHeikoAWiiigAooooAKMUdKKADFFJS0AGKKWigBKKKKACjiiigBce1JRzR3oAPalzxikwaKACgUYNGDQAZoo5ooAKO9GKOaACikooAXNJS0UAHaijFGKAEpaMUYNAB+NFLz/dooA//2Q==";
        var customer = new Customer
        {
            Id =1,
            Nin = "FakeNin",
            FirstName = "John",
            LastName = "Doe",
            Gender = "Male",
            DateOfBirth = DateTime.Now.AddYears(-30),
            PhoneNumber = "+234801111",
            NationalityId = "Romanian",
            IDType = "NIN",
            PermernentResidentialAddress = "1 Some Street, Africa, Earth",
            Photo = Convert.FromBase64String(base64),

        };
        return _mapper.Map<CustomerVm>(customer);
    }
}
//    public string MotherName { get; init; } = null!;
//    public string Height { get; init; } = null!;
//    public string Nin { get; init; } = null!;
//    public string PersonalIdNumber { get; init; } = null!;
//    public string Photo { get; init; } = null!;

