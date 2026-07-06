using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FSLearnUI
{
    public partial class StudentProgressView : UserControl
    {
        private JavaScriptSerializer jsonSerializer;
        private UserData currentUser;
        private List<StudentRowData> allStudentRows = new List<StudentRowData>();

        public StudentProgressView(UserData user)
        {
            InitializeComponent();
            jsonSerializer = new JavaScriptSerializer();
            currentUser = user;
            LoadStudentProgress();
        }

        private void LoadStudentProgress()
        {
            StudentsTableBody.Children.Clear();
            allStudentRows.Clear();

            try
            {
                string studentsPath = FindJsonPath("students.json");
                string progressPath = FindJsonPath("student_progress.json");
                string classroomsPath = FindJsonPath("classrooms.json");

                Dictionary<string, StudentData> allStudents = new Dictionary<string, StudentData>();
                Dictionary<string, ProgressDetail> allProgress = new Dictionary<string, ProgressDetail>();
                Dictionary<string, ClassroomData> allClassrooms = new Dictionary<string, ClassroomData>();

                if (File.Exists(studentsPath))
                    allStudents = jsonSerializer.Deserialize<Dictionary<string, StudentData>>(File.ReadAllText(studentsPath)) ?? new Dictionary<string, StudentData>();

                if (File.Exists(progressPath))
                    allProgress = jsonSerializer.Deserialize<Dictionary<string, ProgressDetail>>(File.ReadAllText(progressPath)) ?? new Dictionary<string, ProgressDetail>();

                if (File.Exists(classroomsPath))
                    allClassrooms = jsonSerializer.Deserialize<Dictionary<string, ClassroomData>>(File.ReadAllText(classroomsPath)) ?? new Dictionary<string, ClassroomData>();

                // Build lookup: student id -> classroom name
                Dictionary<string, string> studentClassroom = new Dictionary<string, string>();
                foreach (var kv in allClassrooms)
                {
                    if (kv.Value.students != null)
                        foreach (var sid in kv.Value.students)
                            studentClassroom[sid] = kv.Value.name;
                }

                int rowNum = 1;
                int totalLessons = 0;
                int totalAccuracy = 0;
                int completedAllCount = 0;

                foreach (var kv in allStudents)
                {
                    string sid = kv.Key;
                    StudentData student = kv.Value;

                    int alphaComp = 0, basicComp = 0, interComp = 0;
                    double avgScore = 0;

                    if (allProgress.ContainsKey(sid) && allProgress[sid] != null)
                    {
                        var prog = allProgress[sid];
                        if (prog.module_progress != null)
                        {
                            if (prog.module_progress.ContainsKey("alphabet")) alphaComp = prog.module_progress["alphabet"].completed;
                            if (prog.module_progress.ContainsKey("basic")) basicComp = prog.module_progress["basic"].completed;
                            if (prog.module_progress.ContainsKey("intermediate")) interComp = prog.module_progress["intermediate"].completed;
                        }
                        avgScore = prog.total_score > 0 && prog.total_lessons > 0
                            ? (prog.total_score / (double)(prog.total_lessons * 100)) * 100.0
                            : student.performance?.average_score ?? 0;
                    }

                    int total = alphaComp + basicComp + interComp;
                    totalLessons += total;
                    totalAccuracy += (int)avgScore;
                    if (alphaComp >= 26 && basicComp >= 5 && interComp >= 5) completedAllCount++;

                    string classroomName = studentClassroom.ContainsKey(sid) ? studentClassroom[sid] : "—";
                    string statusText = total == 0 ? "Not Started" : (alphaComp >= 26 && basicComp >= 5 && interComp >= 5 ? "Completed" : "Learning");

                    var row = new StudentRowData
                    {
                        RowNum = rowNum,
                        StudentId = sid,
                        Name = student.name,
                        ClassroomName = classroomName,
                        AlphaComp = alphaComp,
                        BasicComp = basicComp,
                        InterComp = interComp,
                        Total = total,
                        StatusText = statusText,
                        Accuracy = (int)avgScore
                    };

                    allStudentRows.Add(row);
                    rowNum++;
                }

                // Update summary stats
                StatTotalStudents.Text = allStudentRows.Count.ToString();
                StatAvgLessons.Text = allStudentRows.Count > 0 ? (totalLessons / allStudentRows.Count).ToString() : "0";
                StatAvgAccuracy.Text = allStudentRows.Count > 0 ? $"{totalAccuracy / allStudentRows.Count}%" : "0%";
                StatCompletedAll.Text = completedAllCount.ToString();

                RenderRows(allStudentRows);
            }
            catch (Exception ex)
            {
                var errLabel = new TextBlock
                {
                    Text = $"Error loading progress: {ex.Message}",
                    FontSize = 14,
                    Foreground = Brushes.Tomato,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 20, 0, 0)
                };
                StudentsTableBody.Children.Add(errLabel);
            }
        }

        private void RenderRows(List<StudentRowData> rows)
        {
            StudentsTableBody.Children.Clear();

            if (rows.Count == 0)
            {
                StudentsTableBody.Children.Add(new TextBlock
                {
                    Text = "No students found.",
                    FontSize = 14,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 30, 0, 0)
                });
                return;
            }

            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                var rowBorder = new Border
                {
                    Background = i % 2 == 0
                        ? new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC))
                        : Brushes.White,
                    BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(16, 12, 16, 12)
                };

                var rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(75) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });

                // # 
                rowGrid.Children.Add(MakeCell(r.RowNum.ToString(), "#64748B", 13, HorizontalAlignment.Center, 0));
                // Name
                var nameText = new TextBlock { Text = r.Name, FontSize = 13.5, FontWeight = System.Windows.FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x0F, 0x17, 0x2A)), VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(nameText, 1);
                rowGrid.Children.Add(nameText);
                // Section
                var sectionText = new TextBlock { Text = r.ClassroomName, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x3B, 0x82, 0xF6)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(sectionText, 2);
                rowGrid.Children.Add(sectionText);
                // Alphabet
                rowGrid.Children.Add(MakeCell($"{r.AlphaComp}/26", "#475569", 13, HorizontalAlignment.Center, 3));
                // Basic
                rowGrid.Children.Add(MakeCell($"{r.BasicComp}/5", "#475569", 13, HorizontalAlignment.Center, 4));
                // Intermed
                rowGrid.Children.Add(MakeCell($"{r.InterComp}/5", "#475569", 13, HorizontalAlignment.Center, 5));
                // Total
                var totalColor = r.Total > 0 ? "#60A5FA" : "#64748B";
                rowGrid.Children.Add(MakeCell($"{r.Total}/36", totalColor, 13, HorizontalAlignment.Center, 6, bold: true));

                // Status badge
                string statusIcon = r.StatusText == "Learning" ? "🏅" : (r.StatusText == "Completed" ? "✅" : "⌛");
                Color statusColor = r.StatusText == "Learning"
                    ? Color.FromRgb(0xF5, 0x9E, 0x0B)
                    : r.StatusText == "Completed"
                        ? Color.FromRgb(0x10, 0xB9, 0x81)
                        : Color.FromRgb(0x64, 0x74, 0x8B);
                var statusStack = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                statusStack.Children.Add(new TextBlock { Text = statusIcon, FontSize = 12, Margin = new Thickness(0, 0, 4, 0) });
                statusStack.Children.Add(new TextBlock { Text = r.StatusText, FontSize = 12, FontWeight = System.Windows.FontWeights.SemiBold, Foreground = new SolidColorBrush(statusColor) });
                Grid.SetColumn(statusStack, 7);
                rowGrid.Children.Add(statusStack);

                // Accuracy bar + percent
                var accStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var accText = new TextBlock
                {
                    Text = $"{r.Accuracy}%",
                    FontSize = 12,
                    FontWeight = System.Windows.FontWeights.Bold,
                    Foreground = r.Accuracy >= 70 ? new SolidColorBrush(Color.FromRgb(0x10, 0xB9, 0x81)) : new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B)),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 0, 0, 3)
                };
                var accBar = new ProgressBar
                {
                    Value = r.Accuracy,
                    Height = 5,
                    Background = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                    Foreground = r.Accuracy >= 70 ? new SolidColorBrush(Color.FromRgb(0x10, 0xB9, 0x81)) : new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B)),
                    BorderThickness = new Thickness(0),
                    Width = 70
                };
                accStack.Children.Add(accText);
                accStack.Children.Add(accBar);
                Grid.SetColumn(accStack, 8);
                rowGrid.Children.Add(accStack);

                rowBorder.Child = rowGrid;
                StudentsTableBody.Children.Add(rowBorder);
            }
        }

        private TextBlock MakeCell(string text, string hexColor, double fontSize, HorizontalAlignment ha, int col, bool bold = false)
        {
            var tb = new TextBlock
            {
                Text = text,
                FontSize = fontSize,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hexColor)),
                HorizontalAlignment = ha,
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = bold ? System.Windows.FontWeights.Bold : System.Windows.FontWeights.Normal
            };
            Grid.SetColumn(tb, col);
            return tb;
        }

        private void RefreshBtn_Click(object sender, RoutedEventArgs e)
        {
            LoadStudentProgress();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string query = SearchBox.Text?.ToLower() ?? "";
            var filtered = string.IsNullOrWhiteSpace(query)
                ? allStudentRows
                : allStudentRows.Where(r => r.Name.ToLower().Contains(query) || r.ClassroomName.ToLower().Contains(query)).ToList();
            RenderRows(filtered);
        }

        private string FindJsonPath(string filename)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] paths = {
                System.IO.Path.Combine(baseDir, "data", filename),
                System.IO.Path.Combine(baseDir, "..", "data", filename),
                System.IO.Path.Combine(baseDir, "..", "..", "data", filename),
                System.IO.Path.Combine(baseDir, "..", "..", "..", "data", filename),
                System.IO.Path.Combine(baseDir, "..", "..", "..", "..", "backend", "data", filename),
                @"C:\Users\dexte\Documents\GitHub\FSLearn\backend\data\" + filename
            };
            foreach (var p in paths)
                if (File.Exists(p)) return System.IO.Path.GetFullPath(p);
            return paths[0];
        }
    }

    public class StudentRowData
    {
        public int RowNum { get; set; }
        public string StudentId { get; set; }
        public string Name { get; set; }
        public string ClassroomName { get; set; }
        public int AlphaComp { get; set; }
        public int BasicComp { get; set; }
        public int InterComp { get; set; }
        public int Total { get; set; }
        public string StatusText { get; set; }
        public int Accuracy { get; set; }
    }
}
