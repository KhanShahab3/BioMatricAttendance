using BioMatricAttendance.AttendenceContext;
using BioMatricAttendance.DTOsModel;
using BioMatricAttendance.Helper;
using BioMatricAttendance.Models;
using BioMatricAttendance.Response;
using Microsoft.EntityFrameworkCore;

namespace BioMatricAttendance.Repositories
{
    public class InstituteRepository:IInstituteRepository
    {
        private readonly AppDbContext _appContext;
        public InstituteRepository(AppDbContext appDbContext)
        {
            _appContext = appDbContext;
        }
        public async Task AddInstitute(Institute institute)
        {
            await _appContext.Institutes.AddAsync(institute);
          
        }
        public async Task<Institute?> GetInstituteById(int id)
        {
            var institute = await _appContext.Institutes
                .Include(i => i.Region)
                .Include(i => i.BiomatricDevices)
                .Include(t=>t.District)
                .Where(i => i.IsDeleted == false) 
                .FirstOrDefaultAsync(i => i.Id == id);

            return institute;
        }
        public async Task<List<Institute>> GetAllInstitutes()
        {
            var institutes = await _appContext.Institutes
                .Include(i => i.Region)
                .Include(i => i.BiomatricDevices)
                .Include(t => t.District)
                .Where(i => i.IsDeleted == false)
                .ToListAsync();
            return institutes;
        }

        public async Task<(List<Institute> Items, int TotalCount)> GetInstitutePaged(int page, int pageSize)
        {
            if (page < 1)
            {
                page = 1;
            }
            if (pageSize < 1)
            {

                pageSize = 20;
            }
            var query = _appContext.Institutes
                .AsNoTracking()
                .Include(i => i.Region)
                .Include(i => i.BiomatricDevices)
                .OrderBy(i => i.Id);
            var totalCount=await query.CountAsync();
            var items = await query.Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return (items, totalCount);

        }



        public async Task<List<Institute>> GetInstituteCourses()
        {
            var instituteCourses = await _appContext.Institutes
                .Include(ic => ic.Region)
                .Include(ic => ic.Courses)
                .Where(ic => ic.IsDeleted == false)
                .ToListAsync();
            return instituteCourses;
        }

        public async Task<Institute> UpdateInstitute(Institute institute)
        {
            var isInstitute = await _appContext.Institutes.FindAsync(institute.Id);
            if (isInstitute != null)
            {
                isInstitute.InstituteName = institute.InstituteName;
                isInstitute.Address = institute.Address;
                isInstitute.ContactNumber = institute.ContactNumber;
                isInstitute.Email = institute.Email;
                isInstitute.DDOCODE = institute.DDOCODE;
                isInstitute.ContactPerson = institute.ContactPerson;
                isInstitute.UpdatedAt = DateTime.UtcNow;
                isInstitute.RegionId = institute.RegionId;
                await _appContext.SaveChangesAsync();
            }
            return institute;
        }
        public async Task<bool> DeleteInstitute(int id)
        {
            var institute = await _appContext.Institutes.FindAsync(id);

            if (institute != null)
            {
               
                institute.IsDeleted = true;

              
                _appContext.Institutes.Update(institute);

                
                await _appContext.SaveChangesAsync();
                return true;
            }

            return false;
        }
        public async Task<InstituteInfoDto?> GetInstituteName(int? instituteId)
        {
            return await _appContext.Institutes
                .Where(i => i.Id == instituteId && !i.IsDeleted)
                .Select(i => new InstituteInfoDto
                {
                    InstituteName = i.InstituteName,
                    Address = i.Address
                })
                .FirstOrDefaultAsync();
        }
 
         public async Task<List<BiomatricDevice>> GetInstituteWiseDevice(int InstituteId)
        {
           return await _appContext.BiomatricDevices.Where(x=>x.InstituteId==InstituteId&& x.isRegistered).ToListAsync();
        }
        public async Task<List<InstituteCandidateResponse>> GetInstituteWiseCandidate(int InstituteId) {
        
          
         var devcies= await _appContext.BiomatricDevices.Where(x => x.InstituteId == InstituteId && x.isRegistered).ToListAsync();
            var devicesIds = devcies.Select(i => i.DeviceId).ToList();
            var FacilitydeviceIds = devcies.Where(x => x.isFacilityDevice).Select(d => d.DeviceId).ToList();
            var StudentdeviceIds = devcies.Where(x => !x.isFacilityDevice).Select(d => d.DeviceId).ToList();
            var candidates = await _appContext.Candidates.Where(c => StudentdeviceIds.Contains(c.DeviceId))
     .Select(s => new InstituteCandidateResponse
     {
         Id = s.Id,
         Name = s.Name,
         gender = s.gender.Value,
         EmployeeId=s.EmployeeId,
         Designation=s.Designation
     })
     .ToListAsync();
            return candidates;
        }
      public async  Task<List<InstituteFacultyResponse>> GetInstituteWiseFaculty(int InstituteId)
        {
            var devcies = await _appContext.BiomatricDevices.Where(x => x.InstituteId == InstituteId && x.isRegistered && x.isFacilityDevice).ToListAsync();
            var devicesIds = devcies.Select(i => i.DeviceId).ToList();

            var facilities = await _appContext.Candidates.Where(s => devicesIds.Contains(s.DeviceId))
             .Select(s => new InstituteFacultyResponse
             {
                 Id = s.Id,
                 Name = s.Name,
                 gender = s.gender.Value,
                 Designation=s.Designation
             })
             .ToListAsync();
                    return facilities;
                }

        public async Task<List<InstitutePresentStudentResponse>> GetPresentStudentByInstitute(int InstituteId, DateTime? StartDate, DateTime? EndDate)
        {
            var (startUtc, endUtc) = DateTimeHelper.GetUtcRangeForPakistanDate(StartDate, EndDate);
            var devcies = await _appContext.BiomatricDevices.Where(x => x.InstituteId == InstituteId && x.isRegistered && !x.isFacilityDevice).ToListAsync();
            var devicesIds = devcies.Select(i => i.DeviceId).ToList();


            if (!devicesIds.Any())
                return new List<InstitutePresentStudentResponse>();

           
            var candidates = await _appContext.Candidates
                .Where(c => devicesIds.Contains(c.DeviceId) && c.Enable)
                .Select(c => new { c.DeviceId, c.DeviceUserId, c.Name ,c.Id})
                .AsNoTracking()
                .ToListAsync();

            if (!candidates.Any())
                return new List<InstitutePresentStudentResponse>();

            var validPairs = new HashSet<string>(candidates.Select(c => $"{c.DeviceId}:{c.DeviceUserId}"));
            var candidateUserIds = candidates.Select(c => c.DeviceUserId).Distinct().ToList();


            var logs = await _appContext.TimeLogs
            .Where(t => devicesIds.Contains(t.DeviceId)
                        && candidateUserIds.Contains(t.DeviceUserId)
                        && t.PunchTime >= startUtc
                        && t.PunchTime < endUtc)
            .AsNoTracking()
            .ToListAsync();
            var logsByCandidateKey = logs
    .Where(t => validPairs.Contains($"{t.DeviceId}:{t.DeviceUserId}"))
    .GroupBy(t => new { t.DeviceId, t.DeviceUserId })
    .ToDictionary(g => $"{g.Key.DeviceId}:{g.Key.DeviceUserId}", g => g.ToList());

            //if (!logs.Any())
            //    return new List<InstitutePresentStudentResponse>();

            var result = candidates.Select(candidate =>
            {
                var key = $"{candidate.DeviceId}:{candidate.DeviceUserId}";
                var hasLogs = logsByCandidateKey.TryGetValue(key, out var candidateLogs);

                var firstPunch = hasLogs ? candidateLogs!.Min(x => x.PunchTime) : (DateTime?)null;
                var lastPunch = hasLogs ? candidateLogs!.Max(x => x.PunchTime) : (DateTime?)null;

                return new InstitutePresentStudentResponse
                {
                    CandidateId = candidate.Id,
                    DeviceUserId = candidate.DeviceUserId,
                    DeviceId = candidate.DeviceId,
                    StudentName = candidate.Name,
                    IsPresent = hasLogs,
                    PunchDate = firstPunch?.Date,           
                    FirstPunch = firstPunch?.ToString("HH:mm:ss"),
                    LastPunch = lastPunch?.ToString("HH:mm:ss"),
                };
            }).ToList();
                        return result;
        }


        public async Task<List<InstitutePresentFaculityResponse>> GetPresentFaculityByInstitute(int InstituteId, DateTime? StartDate, DateTime? EndDate)
        {
            var (startUtc, endUtc) = DateTimeHelper.GetUtcRangeForPakistanDate(StartDate, EndDate);

            var deviceIds = await _appContext.BiomatricDevices
                .Where(d => d.InstituteId == InstituteId && d.isRegistered && d.isFacilityDevice && !d.IsDeleted)
                .Select(d => d.DeviceId)
                .ToListAsync();

            if (!deviceIds.Any())
                return new List<InstitutePresentFaculityResponse>();

            var candidates = await _appContext.Candidates
                .Where(c => deviceIds.Contains(c.DeviceId) && c.Enable )
                .Select(c => new { c.DeviceId, c.DeviceUserId, c.Name, c.Id })
                .AsNoTracking()
                .ToListAsync();

            if (!candidates.Any())
                return new List<InstitutePresentFaculityResponse>();

            var validPairs = new HashSet<string>(candidates.Select(c => $"{c.DeviceId}:{c.DeviceUserId}"));
            var candidateUserIds = candidates.Select(c => c.DeviceUserId).Distinct().ToList();

            var logs = await _appContext.TimeLogs
                .Where(t => deviceIds.Contains(t.DeviceId)
                            && candidateUserIds.Contains(t.DeviceUserId)
                            && t.PunchTime >= startUtc
                            && t.PunchTime < endUtc)
                .AsNoTracking()
                .ToListAsync();

            var logsByCandidateKey = logs
                .Where(t => validPairs.Contains($"{t.DeviceId}:{t.DeviceUserId}"))
                .GroupBy(t => new { t.DeviceId, t.DeviceUserId })
                .ToDictionary(g => $"{g.Key.DeviceId}:{g.Key.DeviceUserId}", g => g.ToList());

            var result = candidates.Select(candidate =>
            {
                var key = $"{candidate.DeviceId}:{candidate.DeviceUserId}";
                var hasLogs = logsByCandidateKey.TryGetValue(key, out var candidateLogs);

                var firstPunch = hasLogs ? candidateLogs!.Min(x => x.PunchTime) : (DateTime?)null;
                var lastPunch = hasLogs ? candidateLogs!.Max(x => x.PunchTime) : (DateTime?)null;

                return new InstitutePresentFaculityResponse
                {
                    CandidateId = candidate.Id,
                    DeviceUserId = candidate.DeviceUserId,
                    DeviceId = candidate.DeviceId,
                    FaculityName = candidate.Name,
                    IsPresent = hasLogs,
                    PunchDate = firstPunch?.Date,
                    FirstPunch = firstPunch?.ToString("HH:mm:ss"),
                    LastPunch = lastPunch?.ToString("HH:mm:ss"),
                };
            }).ToList();

            return result;
        }

    }
}
//device userId and deviceId source device table
//faculity name source candidate table 
//punch date and first punch and last punch source time logs 
//filter by instituteId and date range 
//filert device id and select userId and deviceId 
//      
