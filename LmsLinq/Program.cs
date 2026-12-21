using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;
using static System.Collections.Specialized.BitVector32;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);



// Q01 - Method Syntax

var today = new DateTime(2026, 3, 15);


var students = db.StudentList
      .Where(student => student.AdmissionDate.Year == 2025 &&
      (student.User.LastLoginAtUtc is null || student.User.LastLoginAtUtc <= today.AddDays(-30)))
      .OrderBy(student => student.User.LastLoginAtUtc)
      .Select(student => new
      {
          student.StudentNumber,
          FullName = $"{student.User.FirstName} {student.User.LastName}",
          LastLogin = student.User.LastLoginAtUtc 

      });

foreach (var student in students)
{
    Console.WriteLine(
        $"{student.StudentNumber} {student.FullName} " +
        $"last login: {student.LastLogin?.ToString("yyyy-MM-dd") ?? "never"}");
}



// Q01 - Query Syntax

var result2 =
    from student in db.StudentList
    where student.AdmissionDate.Year == 2025 &&
          (student.User.LastLoginAtUtc == null ||
           student.User.LastLoginAtUtc <= today.AddDays(-30))
    orderby student.User.LastLoginAtUtc
    select new
    {
        student.StudentNumber,
        FullName = student.User.FirstName + " " +
                   student.User.LastName,
        LastLogin = student.User.LastLoginAtUtc
    };

foreach (var student in result2)
{
    Console.WriteLine(
        $"{student.StudentNumber} {student.FullName} " +
        $"last login: {student.LastLogin?.ToString("yyyy-MM-dd") ?? "never"}");
}




//Q-02

var lessons = db.CourseList.
             Where(course => course.Code == "CS101")
            .SelectMany(course => course.Modules)
            .Where(module => module.SortOrder == 1)
            .SelectMany(module => module.Lessons)
            .OrderBy(lesson => lesson.SortOrder)
            .Select(lesson => new
            {
                lesson.SortOrder,
                lesson.Title,
                lesson.EstimatedMinutes

            });

foreach (var lesson in lessons)
{
    Console.WriteLine(
        $"{lesson.SortOrder}. {lesson.Title} " +
        $"({lesson.EstimatedMinutes} min)");
}

Console.WriteLine(
    $"Total time: {lessons.Sum(lesson => lesson.EstimatedMinutes ?? 0)} min");


// Q02 - Query Syntax

var lessons2 =
    (from course in db.CourseList
     where course.Code == "CS101"
     from module in course.Modules
     where module.SortOrder == 1
     from lesson in module.Lessons
     orderby lesson.SortOrder
     select new
     {
         lesson.SortOrder,
         lesson.Title,
         lesson.EstimatedMinutes
     }).ToList();

foreach (var lesson in lessons2)
{
    Console.WriteLine(
        $"{lesson.SortOrder}. {lesson.Title} " +
        $"({lesson.EstimatedMinutes} min)");
}

Console.WriteLine(
    $"Total time: {lessons2.Sum(lesson => lesson.EstimatedMinutes ?? 0)} min");


//Q03

var emptySections = db.SectionList
              .Where(section => section.Term.TermCode == "2026-SPRING" && !section.Enrollments.Any())
              .Select(section => new
              {
                  section.SectionCode,
                  CourseTitle = section.Course.Title,
                  section.Capacity

              });

foreach (var section in emptySections)
{
    Console.WriteLine(
        $"{section.SectionCode} {section.CourseTitle} " +
        $"(capacity {section.Capacity})");
}


//Q-04

var seniorInstructors = db.InstructorList
            .Where(instructor=>instructor.Department.Code=="SE")
            .OrderBy(instructor => instructor.HireDate)
            .Take(5)
            .Select(instructor => new
            {
                FullName = instructor.User.FirstName + " " + instructor.User.LastName,
                instructor.HireDate,
                instructor.AcademicTitle
            });

foreach (var instructor in seniorInstructors)
{
    Console.WriteLine(
        $"{instructor.HireDate:yyyy-MM-dd} " +
        $"{instructor.FullName}, {instructor.AcademicTitle}");
}

//Q-05

var schedule = db.EnrollmentList
            .Where(enrollment => enrollment.Student.StudentNumber == "S202500108"
                     && enrollment.EnrollmentStatus.Code == "ENROLLED"
                     && enrollment.Section.Term.TermCode == "2026-SPRING")
            .SelectMany(enrollment=>enrollment.Section.MeetingSlots)
            .OrderBy(slot=>"SMTWRF".IndexOf(slot.DayCode))
            .ThenBy(slot => slot.StartTime)
            .Select(slot => new
            {
                slot.DayCode,
                slot.StartTime,
                slot.EndTime,
                CourseTitle = slot.Section.Course.Title,
                CourseCode = slot.Section.Course.Code,
                slot.Section.SectionCode,
                Room=slot.Section.Location
            });


foreach (var slot in schedule)
{
    Console.WriteLine(
        $"{slot.DayCode} " +
        $"{slot.StartTime:HH:mm}-{slot.EndTime:HH:mm} " +
        $"{slot.CourseCode} {slot.CourseTitle} @ {slot.Room}");
}

//Q-06

var instructorDashboard = db.SectionInstructorList.
                        Where(SectionInstructor => SectionInstructor.Section.Term.TermCode == "2026-SPRING"
                              && SectionInstructor.Instructor.EmployeeNumber == "EMP-2015-1000")
                        .Select(SectionInstructor=> SectionInstructor.Section)
                        .Select(section => new
                        {
                            section.SectionCode,
                            CourseTitle = section.Course.Title,
                            section.Capacity,
                            Enrolled=section.Enrollments.Count(enrollment=>enrollment.EnrollmentStatus.Code=="ENROLLED"),

                            Waitlist = section.Enrollments.Count(enrollment=>enrollment.EnrollmentStatus.Code=="WAITLIST"),

                            FillPrecentage = section.Capacity==0 ? 0:
                            section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED") * 100.0 / section.Capacity

                        })
                        .OrderByDescending(section => section.FillPrecentage) ;

foreach (var section in instructorDashboard)
{
    Console.WriteLine(
        $"{section.SectionCode} " +
        $"{section.Enrolled}/{section.Capacity} " +
        $"({section.FillPrecentage:F0}%) " +
        $"waitlist {section.Waitlist}");
}


//Q-07

var paymentSummary = db.PaymentMethodList
                    .Select(method=>new
                        {
                            methodName= method.Name,

                            TotalCollected = method.Payments.Sum(payment => payment.Amount),

                        LargestPayment = method.Payments.Select(payment => payment.Amount)
                                                        .DefaultIfEmpty(0m)
                                                        .Max()
                                                                        })
                    .OrderByDescending(method => method.TotalCollected);

foreach (var method in paymentSummary)
{
    Console.WriteLine(
        $"{method.methodName} " +
        $"{method.TotalCollected:N0} EGP " +
        $"largest {method.LargestPayment:N0}");
}



//Q-08

var availableInstructors = db.InstructorList
                        .Where(instructor => !instructor.SectionAssignments
                               .Any(sectionInstructor => sectionInstructor.Section.Term.TermCode == "2026-SPRING"))
                        .Select(instructor => new
                        {
                            FullName = instructor.User.FirstName + " " + instructor.User.LastName,
                            instructor.AcademicTitle,
                            DepartmentCode= instructor.Department.Code
                        });

foreach (var instructor in availableInstructors)
{
    Console.WriteLine(
        $"{instructor.DepartmentCode} " +
        $"{instructor.FullName} " +
        $"({instructor.AcademicTitle})");
}

//Q-09


var searchWord = "data";

var searchResults = db.CourseList
                    .Where(course => course.Title.Contains(searchWord, StringComparison.OrdinalIgnoreCase))
                    .Cast<Object>()
                    .Concat(db.ProgramList
                    .Where(progam => progam.Name.Contains(searchWord, StringComparison.OrdinalIgnoreCase)))
                    .Cast<Object>()
                    .Concat(db.DepartmentList
                    .Where(department => department.Name.Contains(searchWord, StringComparison.OrdinalIgnoreCase))
                    .Cast<object>()).ToList();

var courseResults = searchResults.OfType<Course>();

Console.WriteLine(
    $"{searchResults.Count} results; Courses tab:");

foreach (var course in courseResults)
{
    Console.WriteLine($"{course.Code} {course.Title}");
}

//Q-10

// Q10

var promotedStudents = db.SectionList
                        .Where(section =>
                            section.Term.TermCode == "2026-SPRING" &&
                            section.Enrollments.Count(enrollment =>
                                enrollment.EnrollmentStatus.Code == "ENROLLED")
                            < section.Capacity)

                        .SelectMany(section => section.Enrollments
                            .Where(enrollment =>
                                enrollment.EnrollmentStatus.Code == "WAITLIST" &&
                                enrollment.WaitlistPosition != null)
                            .OrderBy(enrollment => enrollment.WaitlistPosition)
                            .Take(1));

foreach (var enrollment in promotedStudents)
{
    Console.WriteLine(
        $"{enrollment.Section.SectionCode}: " +
        $"promote {enrollment.Student.StudentNumber} " +
        $"(waitlist #{enrollment.WaitlistPosition})");
}
//Q-11

int PageSize = 10;
int PageNumber = 2;

var Roster=db.EnrollmentList
            .Where(enrollment=>enrollment.Section.SectionCode== "CS101-T6-S1" && enrollment.EnrollmentStatus.Code == "ENROLLED")
            .OrderBy(enrollment => enrollment.Student.User.LastName)
            .ThenBy(enrollment => enrollment.Student.User.FirstName)
            .Skip((PageNumber - 1) * PageSize)
            .Take(PageSize)
            
            .Select(enrollment => new
            {
                FirstName = enrollment.Student.User.FirstName,
                LastName = enrollment.Student.User.LastName
            });


foreach (var student in Roster) 
{
    Console.Write($"{student.LastName}, {student.FirstName} | ");
}
Console.WriteLine();
//Q-12

var invoice = db.InvoiceList
                    .Where(invoice => invoice.InvoiceNumber == "INV-2026-SPRING-S202100014")
                    .Select(invoice => new
                    {
                        invoice.Items,
                        Total = invoice.TotalAmount,
                        Paid = invoice.PaidAmount,
                        Remaining = invoice.TotalAmount - invoice.PaidAmount
                    }).FirstOrDefault();


if (invoice != null)
{
    foreach (var item in invoice.Items)
    {
        Console.WriteLine(
            $"{item.Description}                 {item.LineAmount}");
    }

    Console.WriteLine(
        $"Total {invoice.Total } " +
        $"Paid {invoice.Paid } " +
        $"Remaining {invoice.Remaining }");
}
else
{
    Console.WriteLine("Invoice not found");
}


//Q-13

var emailBatches = db.InvoiceList
                    .Where(invoice=>invoice.PaidAmount<invoice.TotalAmount)
                    .Select(invoice=>invoice.Student.User.Email)
                    .Distinct()
                    .OrderBy(email => email)
                    .Chunk(100);

foreach (var batch in emailBatches)
{
    Console.WriteLine(
        $"batch of {batch.Length}: " +
        $"{batch.First()} .. {batch.Last()}");
}


//Q-14


var studentInfo = db.ProgramMembershipList
    .Where(membership =>
        membership.Student.StudentNumber == "S202400059" &&
        membership.IsActive &&
        !membership.IsDeleted)
    .Select(membership => new
    {
        membership.Program,

        PassedCourses = membership.Student.Enrollments
            .Where(enrollment =>
               
                enrollment.FinalScore != null &&
                enrollment.FinalScore >=
                    enrollment.Section.Course.PassingScore)
            .ToList()
    })
    .FirstOrDefault();


if (studentInfo != null)
{
    var eligibleCourses = studentInfo.Program.ProgramCourses

        .Select(programCourse => programCourse.Course)
        .Where(course => !studentInfo.PassedCourses.Any(Enrollment => Enrollment.Section.Course.Id == course.Id))
        .Where(course => course.Prerequisites.All(prequisite => studentInfo.PassedCourses.Any(Enrollment => Enrollment.Section.Course.Id == prequisite.PrerequisiteCourseId
                                                                                            && Enrollment.FinalScore >= prequisite.MinimumGradePercent)))

        .Select(course => course.Code)
        .ToList();

    var passedCount = studentInfo.PassedCourses
    .Select(enrollment => enrollment.Section.CourseId)
    .Distinct()
    .Count();

    Console.WriteLine(
        $"{studentInfo.Program.Code}, " +
        $"passed {passedCount} courses");

    Console.WriteLine(string.Join(", ", eligibleCourses));
}

//Q-15

var probationStudents = db.EnrollmentList
                      .Where(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED"
                          && enrollment.Section.Term.TermCode == "2026-SPRING"
                          && enrollment.Student.CurrentGpa < 2.0m
                          && enrollment.AttendanceRecords.Any(AttendanceRecord => AttendanceRecord.AttendanceStatus.Code == "ABSENT"))

                      .OrderBy(enrollment => enrollment.Student.Id)
                      .ThenBy(enrollment => enrollment.Section.Course.Code)
                      .Select(enrollment => new
                      {
                          enrollment.Student.StudentNumber,
                          enrollment.Student.CurrentGpa,
                          CourseCode = enrollment.Section.Course.Code
                      }).Distinct();

foreach (var student in probationStudents)
{
    Console.WriteLine(
        $"{student.StudentNumber} " +
        $"{student.CurrentGpa:F2} " +
        $"{student.CourseCode}");
}

//Q-16

var perfectAttendance = db.EnrollmentList
        .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING"
         && enrollment.Section.AttendanceSessions.Any()
        && enrollment.Section.AttendanceSessions.All(session =>enrollment.AttendanceRecords
                                                     .Any(record=>record.AttendanceStatus.Code != "LATE"
                                                           && record.AttendanceSessionId==session.Id
                                                           &&record.MinutesLate==0
                                                           &&record.AttendanceStatus.CountsAsPresent)))


            .Select(enrollment => new
            {
                enrollment.Student.StudentNumber,
                CourseCode = enrollment.Section.Course.Code,
                SessionCount = enrollment.Section.AttendanceSessions.Count()
            });

foreach (var student in perfectAttendance)
{
    Console.WriteLine(
        $"{student.StudentNumber} " +
        $"{student.CourseCode} " +
        $"({student.SessionCount} sessions)");
}

//Q-17

var atRiskStudents=db.StudentList
                    .Where(student=>student.CurrentGpa < 2.0m
                    && student.Enrollments.Any(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING"
                    &&enrollment.EnrollmentStatus.Code == "ENROLLED")
                    )
                    .Select(student => new
                    {
                        student.StudentNumber,
                        student.CurrentGpa,

                        Debt = student.Invoices.Where(invoice => invoice.PaidAmount < invoice.TotalAmount)
                                               .Sum(invoice => invoice.TotalAmount - invoice.PaidAmount)

                    })

                    .Where(student => student.Debt > 0)
                    .OrderBy(student => student.CurrentGpa)
                    .ThenByDescending(student => student.Debt);

foreach (var student in atRiskStudents)
{
    Console.WriteLine(
        $"{student.StudentNumber} " +
        $"GPA {student.CurrentGpa:F2} " +
        $"owes {student.Debt}");
}


//Q-18
var hardestCourses=db.CourseList
                    .Select(course => new
                    {
                        course.Code,
                        Scores = course.Sections.Where(Section => Section.Term.TermCode == "2025-SPRING")
                                                  .SelectMany(section => section.Enrollments)
                                                  .Where(enrollment => enrollment.FinalGrade != null)
                                                  .Select(enrollment => enrollment.FinalScore)
                                                  .ToList()

                    })
                    .Select(course => new
                    {
                        course.Code,
                        AverageScore = course.Scores.Any() ? course.Scores.Average() : 0,
                        MinScore = course.Scores.Min(),
                        MaxScore = course.Scores.Max()
                    })
                    .OrderBy(course => course.AverageScore)
                    .Take(5);

foreach (var course in hardestCourses)
{
    Console.WriteLine(
        $"{course.Code} " +
        $"avg {course.AverageScore:F2} " +
        $"min {course.MinScore:F2} " +
        $"max {course.MaxScore:F2}");
}


//Q-19

// Q19

var transcript = db.EnrollmentList
                .Where(enrollment =>
                    enrollment.Student.StudentNumber == "S202300178" &&
                    enrollment.FinalGrade != null &&
                    enrollment.FinalScore != null)

                .OrderBy(enrollment => enrollment.Section.Term.StartDate)
                .ThenBy(enrollment => enrollment.Section.Course.Code)

                .Select(enrollment => new
                {
                    Term = enrollment.Section.Term.TermCode,
                    CourseId = enrollment.Section.Course.Id,
                    CourseCode = enrollment.Section.Course.Code,
                    enrollment.FinalGrade,
                    enrollment.FinalScore,
                    enrollment.Section.Course.CreditHours,
                    enrollment.Section.Course.PassingScore
                })
                .ToList();

foreach (var course in transcript)
{
    Console.WriteLine(
        $"{course.Term} " +
        $"{course.CourseCode} " +
        $"{course.FinalGrade} " +
        $"{course.CreditHours}h");
}

var earnedCredits = transcript
    .Where(course => course.FinalScore >= course.PassingScore)
    .Select(course => new
    {
        course.CourseId,
        course.CreditHours
    })
    .Distinct()
    .Sum(course => course.CreditHours);

var lastTerm = transcript.LastOrDefault()?.Term ?? "N/A";

Console.WriteLine($"Credits earned: {earnedCredits}");
Console.WriteLine($"Last term studied: {lastTerm}");


// Q20

var extraSections = db.CourseList
                    .Select(course => new
                    {
                        course.Code,

                        Sections = course.Sections
                            .Where(section =>
                                section.Term.TermCode == "2026-SPRING")
                            .ToList()
                    })

                    .Where(course => course.Sections.Any())

                    .Where(course => course.Sections.All(section =>
                        section.Capacity > 0 &&
                        section.Enrollments.Count(enrollment =>
                            enrollment.EnrollmentStatus.Code == "ENROLLED")
                        >= section.Capacity * 0.8))

                    .Where(course => course.Sections.Any(section =>
                        section.Enrollments.Any(enrollment =>
                            enrollment.EnrollmentStatus.Code == "WAITLIST")))

                    .Select(course => new
                    {
                        course.Code,
                        SectionCount = course.Sections.Count
                    });

foreach (var course in extraSections)
{
    Console.WriteLine(
        $"{course.Code}: {course.SectionCount} sections");
}