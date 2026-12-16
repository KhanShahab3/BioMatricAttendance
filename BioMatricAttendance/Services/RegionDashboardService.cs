using BioMatricAttendance.DTOsModel;
using BioMatricAttendance.Helper;
using BioMatricAttendance.Models;
using BioMatricAttendance.Repositories;


namespace BioMatricAttendance.Services
{
    public class RegionDashboardService : IRegionDashboardService
    {
     private readonly IRegionDashboardRepository _regionRepo;
        private readonly IInstituteAttendanceRepository _repo;

        public RegionDashboardService(IRegionDashboardRepository regionRepo,IInstituteAttendanceRepository repo)
        {
            _regionRepo = regionRepo;
            _repo= repo;
        }

        public async Task<RegionDashboardDto> GetRegionDashboardAsync(
            int? regionId,
            int? districtId,
            DateTime? startDate,
            DateTime ?endDate
            )
        {
            var (startUtc, endUtc) = DateTimeHelper.GetUtcRangeForPakistanDate(startDate, endDate);
            var institutes = await _regionRepo.GetInstitutesAsync(regionId, districtId);
            var instituteIds = institutes.Select(i => i.Id).ToList();

            if (!instituteIds.Any())
                return new RegionDashboardDto();
            var devices = await _regionRepo.GetDevicesAsync(instituteIds);
            var deviceIds = devices.Select(d => d.DeviceId).ToList();
            var FacilitydeviceIds = devices.Where(x => x.isFacilityDevice).Select(d => d.DeviceId).ToList();
            var StudentdeviceIds = devices.Where(x => !x.isFacilityDevice).Select(d => d.DeviceId).ToList();
            var candidates = await _repo.GetCandidatesByDeviceIds(deviceIds);
            var faculty = candidates.Where(c => FacilitydeviceIds.Contains(c.DeviceId)).ToList();
            var students = candidates.Where(c => StudentdeviceIds.Contains(c.DeviceId)).ToList();

            var logs = await _repo.GetTimeLogs(deviceIds,  startUtc,endUtc);
            var presentIds = logs.Select(l => (int)l.DeviceUserId).Distinct().ToList();

            var activeDeviceIds = logs.Select(t => t.DeviceId).Distinct().ToList();
            var devicesActive = devices
               .Count(d => activeDeviceIds.Contains(d.DeviceId));
            var summary = new RegionDashboardSummaryDto
            {
                TotalInstitutes = institutes.Count,
                TotalFaculty = faculty.Count,
                FacultyPresent = faculty.Count(f => presentIds.Contains(f.DeviceUserId)),
                FacultyAttendancePercentage =
                    faculty.Any()
                        ? Math.Round((decimal)faculty.Count(f => presentIds.Contains(f.DeviceUserId)) / faculty.Count * 100, 1)
                        : 0,

                TotalStudents = students.Count,
                StudentsPresent = students.Count(s => presentIds.Contains(s.DeviceUserId)),
                StudentAttendancePercentage =
                    students.Any()
                        ? Math.Round((decimal)students.Count(s => presentIds.Contains(s.DeviceUserId)) / students.Count * 100, 1)
                        : 0,

                TotalDevices = devices.Count,
                ActiveDevices = devicesActive,
                InactiveDevices = devices.Count - devicesActive,





                StaffMaleCount = candidates.Where(c => FacilitydeviceIds.Contains(c.DeviceId)).ToList().Count(c => c.gender == Gender.Male),
                StaffFemaleCount = candidates.Where(c => FacilitydeviceIds.Contains(c.DeviceId)).ToList().Count(c => c.gender == Gender.Female),

                StudentMaleCount = candidates.Where(c => StudentdeviceIds.Contains(c.DeviceId)).ToList().Count(c => c.gender == Gender.Male ),
                StudentFemaleCount = candidates.Where(c => StudentdeviceIds.Contains(c.DeviceId)).ToList().Count(c => c.gender == Gender.Female),

                TotalCourses = await _regionRepo.GetCourseCountAsync(instituteIds)
            };

          
            var instituteRows = new List<InstituteComparisonDto>();

            foreach (var institute in institutes)
            {
                var instDeviceIds = devices
                    .Where(d => d.InstituteId == institute.Id)
                    .Select(d => d.DeviceId)
                    .ToList();

                var instCandidates = candidates
                    .Where(c => instDeviceIds.Contains(c.DeviceId))
                    .ToList();

                //if (!instCandidates.Any()) continue;
                var instTotalDevices = instDeviceIds.Count;

                var instFaculty = instCandidates.Where(c => FacilitydeviceIds.Contains(c.DeviceId)).ToList();
                var instStudents = instCandidates.Where(c => StudentdeviceIds.Contains(c.DeviceId)).ToList();

                var instLogs = logs.Where(l => instDeviceIds.Contains(l.DeviceId)).ToList();
                var instActiveDeviceIds = instLogs.Select(l => l.DeviceId).Distinct().ToList();
                var instActiveCount = devices.Count(d => instActiveDeviceIds.Contains(d.DeviceId));
                var instInactiveCount = Math.Max(0, instTotalDevices - instActiveCount);

                instituteRows.Add(new InstituteComparisonDto
                {
                    InstituteId = institute.Id,
                    InstituteName = institute.InstituteName,
                    Address = institute.Address,
                    DistrictName = institute.District?.DistrictName ?? "",

                    TotalFaculty = instFaculty.Count,
                    FacultyPresent = instFaculty.Count(f => presentIds.Contains(f.DeviceUserId)),
                    FacultyAttendancePercentage =
                        instFaculty.Any()
                            ? Math.Round((decimal)instFaculty.Count(f => presentIds.Contains(f.DeviceUserId)) / instFaculty.Count * 100, 1)
                            : 0,

                    TotalStudents = instStudents.Count,
                    StudentsPresent = instStudents.Count(s => presentIds.Contains(s.DeviceUserId)),
                    StudentAttendancePercentage =
                        instStudents.Any()
                            ? Math.Round((decimal)instStudents.Count(s => presentIds.Contains(s.DeviceUserId)) / instStudents.Count * 100, 1)
                            : 0,

                    TotalDevices = instDeviceIds.Count,
                    ActiveDevices = instActiveCount,
                    InactiveDevices = instInactiveCount,


                    MaleCount = instCandidates.Count(c => c.gender == Gender.Male),
                    FemaleCount = instCandidates.Count(c => c.gender == Gender.Female),
                });
            }

            return new RegionDashboardDto
            {
                //RegionId = regionId,
                //DistrictId = districtId,
                //Date = reportDate,
                Summary = summary,
                Institutes = instituteRows
            };
        }


        public async Task<RegionalDashboardReportDto> GetRegionalDashboardAsync(
       int regionId,
       int? districtId,
       DateTime? startDate,
       DateTime? endDate)
        {
       var(startUtc, endUtc) = DateTimeHelper.GetUtcRangeForPakistanDate(startDate, endDate);


            var institutes = await _regionRepo.GetInstitutesAsync(regionId, districtId);
            var instituteIds = institutes.Select(i => i.Id).ToList();
            if (!instituteIds.Any())
                return new RegionalDashboardReportDto
                {
                    FacultyAttendanceReport = new List<RegionalFaculityAttendanceDto>(),
                    StudentAttendanceReport = new List<RegionalStudentAttendanceDto>()
                };

            var devices = await _regionRepo.GetDevicesAsync(instituteIds);
            var deviceIds = devices.Select(d => d.DeviceId).ToList();
            var FacilitydeviceIds = devices.Where(x => x.isFacilityDevice).Select(d => d.DeviceId).ToList();
            var StudentdeviceIds = devices.Where(x => !x.isFacilityDevice).Select(d => d.DeviceId).ToList();

            var candidates = await _repo.GetCandidatesByDeviceIds(deviceIds);
            var faculty = candidates.Where(c => FacilitydeviceIds.Contains(c.DeviceId)).ToList();
            var students = candidates.Where(c => StudentdeviceIds.Contains(c.DeviceId)).ToList();

          
            var logs = await _repo.GetTimeLogs(deviceIds, startUtc, endUtc);
            var presentIds = logs.Select(l => (int)l.DeviceUserId).ToHashSet();

            List<RegionalFaculityAttendanceDto> BuildFacultyReport(List<Candidate> facultyUsers)
            {
                var report = new List<RegionalFaculityAttendanceDto>();
                foreach (var institute in institutes)
                {
                    var instDeviceIds = devices
                        .Where(d => d.InstituteId == institute.Id)
                        .Select(d => d.DeviceId)
                        .ToList();

                    var instFaculty = facultyUsers
                        .Where(c => instDeviceIds.Contains(c.DeviceId))
                        .ToList();

                    var presentCount = instFaculty.Count(f => presentIds.Contains(f.DeviceUserId));
                    var totalFaculty = instFaculty.Count;
                    var absentCount = totalFaculty - presentCount;
                    var attendancePct = totalFaculty > 0
                        ? Math.Round((decimal)presentCount / totalFaculty * 100, 1)
                        : 0;

                    report.Add(new RegionalFaculityAttendanceDto
                    {

                        InstituteId = institute.Id,
                        InstituteName = institute.InstituteName,
                        Address = institute.Address,
                        District = institute.District?.DistrictName ?? "",
                        TotalFaculty = totalFaculty,
                        Present = presentCount,
                        AttendancePercentage = attendancePct,
                        Status = attendancePct >= 80 ? "Good" :
                                 attendancePct >= 60 ? "Average" : "Poor"
                    });
                }
                return report;
            }

            List<RegionalStudentAttendanceDto> BuildStudentReport(List<Candidate> studentUsers)
            {
                var report = new List<RegionalStudentAttendanceDto>();
                foreach (var institute in institutes)
                {
                    var instDeviceIds = devices
                        .Where(d => d.InstituteId == institute.Id)
                        .Select(d => d.DeviceId)
                        .ToList();

                    var instStudents = studentUsers
                        .Where(c => instDeviceIds.Contains(c.DeviceId))
                        .ToList();

                    var presentCount = instStudents.Count(s => presentIds.Contains(s.DeviceUserId));
                    var totalStudents = instStudents.Count;
                    var absentCount = totalStudents - presentCount;
                    var attendancePct = totalStudents > 0
                        ? Math.Round((decimal)presentCount / totalStudents * 100, 1)
                        : 0;

                    report.Add(new RegionalStudentAttendanceDto
                    {
                        InstituteName = institute.InstituteName,
                        Address = institute.Address,
                        District = institute.District?.DistrictName ?? "",
                        TotalStudents = totalStudents,
                        Present = presentCount,
                        Absent = absentCount,
                        AttendancePercentage = attendancePct,
                        Status = attendancePct >= 80 ? "Good" :
                                 attendancePct >= 60 ? "Average" : "Poor"
                    });
                }
                return report;
            }



            var facultyReport = BuildFacultyReport(faculty);
            var studentReport = BuildStudentReport(students);

            return new RegionalDashboardReportDto
            {
                TotalInstitutes = institutes.Count,
                TotalFaculty = faculty.Count,
                FacultyPresent = faculty.Count(f => presentIds.Contains(f.DeviceUserId)),
                FacultyAttendancePercentage = faculty.Any()
                    ? Math.Round((decimal)faculty.Count(f => presentIds.Contains(f.DeviceUserId)) / faculty.Count * 100, 1)
                    : 0,

                TotalStudents = students.Count,
                StudentsPresent = students.Count(s => presentIds.Contains(s.DeviceUserId)),
                StudentAttendancePercentage = students.Any()
                    ? Math.Round((decimal)students.Count(s => presentIds.Contains(s.DeviceUserId)) / students.Count * 100, 1)
                    : 0,

                FacultyAttendanceReport = facultyReport,
                StudentAttendanceReport = studentReport
            };
        }




    

    }

}
