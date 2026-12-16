using BioMatricAttendance.AttendenceContext;
using BioMatricAttendance.DTOsModel;
using BioMatricAttendance.Models;
using BioMatricAttendance.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BioMatricAttendance.Services
{
    public class DashboardService:IDashboardService
    {
        private readonly IDashboardRepository _dashboardRepository;
        private readonly AppDbContext _context;
        public DashboardService(IDashboardRepository dashboardRepository,AppDbContext context)
        {
            _dashboardRepository = dashboardRepository;
            _context = context;
        }
        public async Task<SuperAdminDashboardDto> GetSuperAdminDashboardAsync(int regionId, DateTime? startDate,
      DateTime? endDate)


        {

            var institutes = await _dashboardRepository.GetInstitutes(regionId);

            var instituteIds = institutes.Select(i => i.Id).ToList();
            var devices=await _dashboardRepository.GetDevices(instituteIds);
            var devicesIds = devices.Select(d => d.DeviceId).ToList();
            var FacilitydevicesIds = devices.Where(x=>x.isFacilityDevice).Select(d => d.DeviceId).ToList();
            var StudentdevicesIds = devices.Where(x => !x.isFacilityDevice).Select(d => d.DeviceId).ToList();
            var Facilitycandidates = await _dashboardRepository.GetCandidates(FacilitydevicesIds);
            var Studentcandidates = await _dashboardRepository.GetCandidates(StudentdevicesIds);

            var faculityMale= Facilitycandidates.Where(m=>m.gender== Models.Gender.Male).Count();
            var faculityFemale= Facilitycandidates.Where(f=>f.gender==Models.Gender.Female).Count();   
            var studentMale= Studentcandidates.Where(s=>s.gender==Gender.Male).Count();
            var studentFemale= Studentcandidates.Where(s=>s.gender==Gender.Female).Count();

            var faculty = Facilitycandidates.ToList();
            var students = Studentcandidates.ToList();
            List<TimeLogs> FacilitytodayLogs;
            List<TimeLogs> todayLogs;
            List<TimeLogs> StudenttodayLogs;
            if (startDate == null && endDate == null)
            {
                FacilitytodayLogs = await _dashboardRepository.GetTodayLogs(FacilitydevicesIds);
                StudenttodayLogs = await _dashboardRepository.GetTodayLogs(StudentdevicesIds);
                todayLogs = await _dashboardRepository.GetTodayLogs(devicesIds);
            }
            else
            {
                FacilitytodayLogs = await _dashboardRepository.GetTodayLogs(FacilitydevicesIds);
                StudenttodayLogs = await _dashboardRepository.GetTodayLogs(StudentdevicesIds);
                todayLogs = await _dashboardRepository.GetTodayLogs(devicesIds);
            }
            //var todayLogs= await _dashboardRepository.GetTodayLogs(devicesIds,startDate,endDate);
            var FacilitypresentCandidateIds = FacilitytodayLogs
            .Select(t => (int)t.DeviceUserId)
            .Distinct()
            .ToList();
            var StudentpresentCandidateIds = StudenttodayLogs
           .Select(t => (int)t.DeviceUserId)
           .Distinct()
           .ToList();

            var facultyPresent = faculty.Count(f => FacilitypresentCandidateIds.Contains(f.DeviceUserId));
            var studentsPresent = students.Count(s => StudentpresentCandidateIds.Contains(s.DeviceUserId));

            var activeDeviceIds = todayLogs.Select(t => t.DeviceId).Distinct().ToList();
            var devicesActive = devices
              . Where(d=>d.isRegistered==true)
                .Count(d => activeDeviceIds.Contains(d.DeviceId));

            var totalFaculty = faculty.Count;
            var totalStudents = students.Count;
            var facultyPresentPct = totalFaculty > 0 ? (facultyPresent * 100 / totalFaculty) : 0;
            var facultyAbsentPct = 100 - facultyPresentPct;
            var studentsPresentPct = totalStudents > 0 ? (studentsPresent * 100 / totalStudents) : 0;
            var studentsAbsentPct = 100 - studentsPresentPct;

            var instituteRows = new List<InstituteDashboardRowDto>();

            foreach (var institute in institutes)
            {
                var instituteDevices = devices.Where(d => d.InstituteId == institute.Id).ToList();
                var instituteDeviceIds = instituteDevices.Select(d => d.DeviceId).ToList();
                var instituteFacilityDeviceIds = instituteDevices.Where(d => d.isFacilityDevice).Select(d => d.DeviceId).ToList();
                var instituteStudentDeviceIds = instituteDevices.Where(d => !d.isFacilityDevice).Select(d => d.DeviceId).ToList();
                var instituteFacilityCandidates = Facilitycandidates.Where(c => instituteFacilityDeviceIds.Contains(c.DeviceId)).ToList();
                var instituteStudentCandidates = Studentcandidates.Where(c => instituteStudentDeviceIds.Contains(c.DeviceId)).ToList();
                var instituteFaculty = instituteFacilityCandidates.ToList();
                var instituteStudents = instituteStudentCandidates.ToList();

                var instituteTodayLogs = todayLogs.Where(t => instituteDeviceIds.Contains(t.DeviceId)).ToList();
                var institutePresentIds = instituteTodayLogs.Select(t => (int)t.DeviceUserId).Distinct().ToList();

                var instituteActiveDevices = instituteTodayLogs.Select(t => t.DeviceId).Distinct().Count();

                instituteRows.Add(new InstituteDashboardRowDto
                {
                    InstituteId = institute.Id,
                    InstituteName = institute.InstituteName,
                    Address = institute.Address,
                    RegionName = institute.Region?.RegionName ?? "",
                    FacultyPresent = instituteFaculty.Count(f => institutePresentIds.Contains(f.DeviceUserId)),
                    TotalFaculty = instituteFaculty.Count,
                    StudentPresent = instituteStudents.Count(s => institutePresentIds.Contains(s.DeviceUserId)),
                    TotalStudent = instituteStudents.Count,
                    DevicesActive = instituteActiveDevices,
                    DevicesInactive = instituteDevices.Count - instituteActiveDevices
                });
            }

            return new SuperAdminDashboardDto
            {
                TotalInstitutes = institutes.Count,
                TotalFaculty = totalFaculty,
                MaleFaculityCount = faculityMale,
                FemaleFaculityCount = faculityFemale,
                MaleStudentCount = studentMale,
                FemaleStudentCount = studentFemale,
                TotalFacultyPresent = facultyPresent,
                TotalStudents = totalStudents,
                TotalStudentsPresent = studentsPresent,
                TotalDevices = devices.Count,
                TotalDevicesActive = devicesActive,
                TotalRegisteredCourses = await _context.Courses.CountAsync(c => !c.IsDeleted && instituteIds.Contains(c.InstituteId)),
                FacultyPresentPercentage = facultyPresentPct,
                FacultyAbsentPercentage = facultyAbsentPct,
                StudentsPresentPercentage = studentsPresentPct,
                StudentsAbsentPercentage = studentsAbsentPct,
                InstituteDashboardRows = instituteRows
            };
        }
        public async Task<AttendanceDetailedReportDto> GetAttendanceReportAsync(
      int? regionId,
      DateTime? startDate,
      DateTime? endDate)
        {
            var institutes = await _dashboardRepository.GetInstitutes(regionId);
            var instituteIds = institutes.Select(i => i.Id).ToList();
            var devices = await _dashboardRepository.GetDevices(instituteIds);
            var facilitydeviceIds=devices.Where(x=>x.isFacilityDevice).Select(d => d.DeviceId).ToList();
            var studentdeviceIds = devices.Where(d=>d.isFacilityDevice==false).Select(d => d.DeviceId ).ToList();
            var Facilitycandidates = await _dashboardRepository.GetCandidates(facilitydeviceIds);
            var Studentcandidates = await _dashboardRepository.GetCandidates(studentdeviceIds);
            var FacilitycandidateIds= Facilitycandidates.Select(c => c.Id).ToList();
            var studentcandidateIds = Studentcandidates.Select(c => c.Id).ToList();
            var Facilitylogs = await _dashboardRepository.GetLogs(facilitydeviceIds, startDate, endDate);
            var Studentlogs = await _dashboardRepository.GetLogs(studentdeviceIds, startDate, endDate);

            var FacilitypresentCandidateIds = Facilitylogs
        .Select(t => (int)t.DeviceUserId)
        .Distinct()
        .ToList();
            var StudentpresentCandidateIds = Studentlogs
       .Select(t => (int)t.DeviceUserId)
       .Distinct()
       .ToList();
            var facultyReport = new List<InstituteAttendanceRowDto>();
            foreach (var institute in institutes)
            {
                var instituteDeviceIds = devices
                    .Where(d => d.InstituteId == institute.Id && d.isFacilityDevice)
                    .Select(d => d.DeviceId)
                    .ToList();

                var instituteFaculty = Facilitycandidates
                    .Where(c => instituteDeviceIds.Contains(c.DeviceId))
                    .ToList();

                var totalFaculty = instituteFaculty.Count;
                var facultyPresent = instituteFaculty.Count(f => FacilitypresentCandidateIds.Contains(f.DeviceUserId));
                var facultyAbsent = totalFaculty - facultyPresent;
                var attendancePct = totalFaculty > 0 ? (decimal)facultyPresent / totalFaculty * 100 : 0;

                facultyReport.Add(new InstituteAttendanceRowDto
                {
                    InstituteId = institute.Id,
                    InstituteName = institute.InstituteName,
                    Address = institute.Address,
                    Region = institute.Region?.RegionName ?? "",
                    Total = totalFaculty,
                    Present = facultyPresent,
                    Absent = facultyAbsent,
                    AttendancePercentage = Math.Round(attendancePct, 1),
                    Status = GetAttendanceStatus(attendancePct)
                });
            }
            var studentReport = new List<InstituteAttendanceRowDto>();

            foreach (var institute in institutes)
            {
                var instituteDeviceIds = devices
                    .Where(d => d.InstituteId == institute.Id)
                    .Select(d => d.DeviceId)
                    .ToList();

                var instituteStudents = Studentcandidates
                    .Where(c => instituteDeviceIds.Contains(c.DeviceId))
                    .ToList();

                var totalStudents = instituteStudents.Count;
                var studentsPresent = instituteStudents.Count(s => StudentpresentCandidateIds.Contains(s.DeviceUserId));
                var studentsAbsent = totalStudents - studentsPresent;
                var attendancePct = totalStudents > 0 ? (decimal)studentsPresent / totalStudents * 100 : 0;

                studentReport.Add(new InstituteAttendanceRowDto
                {
                        InstituteId = institute.Id,
                    InstituteName = institute.InstituteName,
                    Region = institute.Region?.RegionName ?? "",
                    Total = totalStudents,
                    Present = studentsPresent,
                    Absent = studentsAbsent,
                    AttendancePercentage = Math.Round(attendancePct, 1),
                    Status = GetAttendanceStatus(attendancePct)
                });
            }
            var allFaculty = Facilitycandidates.ToList();
            var allStudents = Studentcandidates.ToList();

            var totalFacultyCount = allFaculty.Count;
            var totalStudentsCount = allStudents.Count;
            var facultyPresentCount = allFaculty.Count(f => FacilitycandidateIds.Contains(f.DeviceUserId));
            var studentsPresentCount = allStudents.Count(s => studentcandidateIds.Contains(s.DeviceUserId));

            var summary = new AttendanceReportSummaryDto
            {
                TotalInstitutes = institutes.Count,
                TotalFaculty = totalFacultyCount,
                FacultyPresent = facultyPresentCount,
                FacultyAttendancePercentage = totalFacultyCount > 0
         ? Math.Round((decimal)facultyPresentCount / totalFacultyCount * 100, 1)
         : 0,
                TotalStudents = totalStudentsCount,
                StudentsPresent = studentsPresentCount,
                StudentAttendancePercentage = totalStudentsCount > 0
         ? Math.Round((decimal)studentsPresentCount / totalStudentsCount * 100, 1)
         : 0,
                StartDate = startDate,
                EndDate = endDate
            };

            return new AttendanceDetailedReportDto
            {
                Summary = summary,
                FacultyReport = facultyReport.OrderByDescending(f => f.AttendancePercentage).ToList(),
                StudentReport = studentReport.OrderByDescending(s => s.AttendancePercentage).ToList()
            };
        }

        public async Task <List<CandidateDTO>>GetCandidate(int? instituteId, int? regionId)
        {
            var deviceQuery = _context.BiomatricDevices.AsQueryable();


            if (instituteId.HasValue)
            {
                deviceQuery = deviceQuery.Where(d => d.InstituteId == instituteId.Value);
            }


            if (regionId.HasValue)
            {

                var regionInstituteIds = _context.Institutes
                    .Where(i => i.RegionId == regionId.Value)
                    .Select(i => i.Id);


                deviceQuery = deviceQuery.Where(d => d.InstituteId != null && regionInstituteIds.Contains(d.InstituteId.Value));
            }


            var matchingDeviceIds = deviceQuery.Select(d => d.DeviceId);

            var result= await _context.Candidates
                .Where(c => matchingDeviceIds.Contains(c.DeviceId))
             .Select(c => new CandidateDTO
             {
                 Id = c.Id,
                 Name = c.Name,
                 Gender = c.gender.HasValue ? c.gender.Value.ToString() : "Unknown",
                 DeviceId = c.DeviceId,
                 Previliges = c.Previliges
             })
        .ToListAsync();

            return result;

        }


        private string GetAttendanceStatus(decimal percentage)
        {
            if (percentage >= 80) return "Good";
            if (percentage >= 60) return "Average";
            return "Poor";
        }
    }
        //public async Task<List<InstituteDashboardRowDto>> InstituteTableAsync(int? regionId)
        //{
        //    return await _dashboardRepository.GetInstituteTableAsync(regionId);
        //}
    }

