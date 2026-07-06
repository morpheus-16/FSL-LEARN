using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FSLearnUI
{
    public partial class ClassroomPortalView : UserControl
    {
        private JavaScriptSerializer jsonSerializer;
        private UserData currentUser;

        private int savedAlphaComp, savedBasicComp, savedInterComp;

        // Practice session TCP
        private TcpClient     practiceTcpClient;
        private NetworkStream practiceStream;
        private Thread        practiceReceiveThread;
        private bool          practiceConnected = false;
        private bool          practiceCameraOn  = false;

        // pagination / filter state
        private List<ClassroomData>   _allClassrooms      = new List<ClassroomData>();
        private List<ClassroomData>   _filteredClassrooms = new List<ClassroomData>();
        private int    _currentPage   = 1;
        private const int PageSize    = 5;
        private string _currentFilter = "all";
        private string _currentSearch = "";

        // Data caches
        private Dictionary<string, StudentData>    _allStudents = new Dictionary<string, StudentData>();
        private Dictionary<string, ProgressDetail> _allProgress = new Dictionary<string, ProgressDetail>();

        // Modals state
        private ClassroomData _activeAddStudentClassroom;
        private ClassroomData _activeEditClassroom;

        // Practice state
        private string _activeStudentId;
        private string _practiceModuleName = "";
        private List<string> _practiceSigns = new List<string>();
        private int _practiceLevelIndex = 0;

        // Guides dictionary for FSL Alphabet (A-Z)
        private static readonly Dictionary<string, string> FslGuides = new Dictionary<string, string>
        {
            { "A", "Make a tight fist, with your thumb resting flat against the outer side of your index finger." },
            { "B", "Extend all four fingers straight up, touching side-by-side, and fold your thumb flat across your palm." },
            { "C", "Curve all your fingers and thumb to form a C-shape, as if holding a cup." },
            { "D", "Point your index finger straight up, while curving your thumb and other fingers so their tips touch." },
            { "E", "Curl all 4 fingers tightly down to rest directly on top of your tucked thumb." },
            { "F", "Touch the tip of your index finger and thumb to form a circle, and extend your other three fingers straight up." },
            { "G", "Extend your thumb and index finger parallel to each other, pointing sideways, like you are pinching the air." },
            { "H", "Extend your index and middle fingers parallel to each other, pointing sideways, while tucking the rest." },
            { "I", "Make a fist and extend only your pinky finger straight up." },
            { "J", "Extend your pinky finger and trace a J-shape in the air." },
            { "K", "Point your index finger straight up, extend your middle finger forward, and rest your thumb against the inside of your index." },
            { "L", "Form an L-shape with your index finger pointing straight up and your thumb pointing sideways." },
            { "M", "Tuck your thumb under your index, middle, and ring fingers, with their tips curled down." },
            { "N", "Tuck your thumb under your index and middle fingers, with their tips curled down." },
            { "O", "Curve all your fingers and thumb so all their tips touch, forming a circle." },
            { "P", "Point your index finger forward, extend your middle finger downward, and rest your thumb against the middle finger (like a downward K)." },
            { "Q", "Point your index finger and thumb downward parallel to each other, like a downward pinch." },
            { "R", "Cross your middle finger over your index finger, while tucking the other fingers." },
            { "S", "Make a tight fist and fold your thumb across the front of your curled fingers." },
            { "T", "Tuck your thumb underneath your curled index finger, while keeping the rest of the fist tight." },
            { "U", "Extend your index and middle fingers straight up, touching side-by-side." },
            { "V", "Extend your index and middle fingers straight up and spread them apart to form a V-shape." },
            { "W", "Extend your index, middle, and ring fingers straight up and spread them apart in a W-shape." },
            { "X", "Curl your index finger into a hook shape, while tucking the rest of your fingers into a fist." },
            { "Y", "Extend your thumb and pinky finger straight out sideways, while curling your middle three fingers down." },
            { "Z", "Use your index finger to trace a Z-shape in the air." }
        };

        // Guides dictionary for Basic FSL words
        private static readonly Dictionary<string, string> BasicGuides = new Dictionary<string, string>
        {
            { "HELLO", "Bring your hand up to your forehead, palm facing down and out, and flick it outward like a salute." },
            { "THANK YOU", "Touch the tips of your fingers of your flat hand to your lips, then move your hand forward and down toward the person." },
            { "PLEASE", "Place your flat hand on your chest and move it in a circular motion clockwise several times." },
            { "SORRY", "Make a fist with your hand (A-handshape) and rub it in a circle over your chest." },
            { "YES", "Make a fist (S-handshape) and tilt it forward and back from the wrist, simulating a nodding head." },
            { "NO", "Snap your index and middle fingers down against your thumb quickly." },
            { "HELP", "Place your closed hand, thumb up, on top of your open flat non-dominant palm, and lift both hands together." },
            { "GOOD", "Place the fingers of your flat hand on your chin, then move it down to rest in your open non-dominant palm." },
            { "BAD", "Touch your fingers to your chin, then move your hand forward and turn it palm down as you drop it." },
            { "LOVE", "Cross both wrists over your chest, palms facing in toward your body." }
        };

        public ClassroomPortalView(UserData user)
        {
            InitializeComponent();
            jsonSerializer = new JavaScriptSerializer();
            currentUser = user;
            LoadClassrooms();
        }

        // ─────────────────────────────────────────────────────────────────
        //  LOAD DATA
        // ─────────────────────────────────────────────────────────────────

        private void LoadClassrooms()
        {
            _allClassrooms.Clear();
            ClassroomsContainer.Children.Clear();

            try
            {
                // Cache students and progress
                string studentsPath = FindStudentsJsonPath();
                string progressPath = FindStudentProgressJsonPath();

                if (File.Exists(studentsPath))
                    _allStudents = jsonSerializer.Deserialize<Dictionary<string, StudentData>>(File.ReadAllText(studentsPath))
                                  ?? new Dictionary<string, StudentData>();
                if (File.Exists(progressPath))
                    _allProgress = jsonSerializer.Deserialize<Dictionary<string, ProgressDetail>>(File.ReadAllText(progressPath))
                                  ?? new Dictionary<string, ProgressDetail>();

                string classroomsPath = FindClassroomsJsonPath();
                if (!File.Exists(classroomsPath)) { ShowEmptyMessage(); return; }

                var dict = jsonSerializer.Deserialize<Dictionary<string, ClassroomData>>(File.ReadAllText(classroomsPath));
                if (dict == null || dict.Count == 0) { ShowEmptyMessage(); return; }

                foreach (var kvp in dict)
                {
                    if (currentUser.role.Equals("teacher", StringComparison.OrdinalIgnoreCase)
                        && kvp.Value.teacher_id != currentUser.id) continue;
                    _allClassrooms.Add(kvp.Value);
                }

                ApplyFilterAndRefresh();
            }
            catch (Exception ex)
            {
                ClassroomsContainer.Children.Add(new TextBlock
                {
                    Text = $"Error loading classrooms: {ex.Message}",
                    FontSize = 13, Foreground = Brushes.Tomato,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 20, 0, 0)
                });
            }
        }

        private void ShowEmptyMessage()
        {
            ClassroomsContainer.Children.Clear();
            ClassroomsContainer.Children.Add(new TextBlock
            {
                Text = "No classrooms found. Use the form above to create one.",
                FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x6B, 0x72, 0x80)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 30, 0, 0)
            });
        }

        // ─────────────────────────────────────────────────────────────────
        //  FILTER / SEARCH / PAGINATION
        // ─────────────────────────────────────────────────────────────────

        private void ApplyFilterAndRefresh()
        {
            _filteredClassrooms = _allClassrooms.Where(room =>
            {
                if (!string.IsNullOrEmpty(_currentSearch)
                    && !room.name.ToLower().Contains(_currentSearch.ToLower()))
                    return false;
                switch (_currentFilter)
                {
                    case "alpha": return HasModuleProgress(room, "alphabet");
                    case "basic": return HasModuleProgress(room, "basic");
                    case "inter": return HasModuleProgress(room, "intermediate");
                    default:      return true;
                }
            }).ToList();

            _currentPage = 1;
            RenderPage();
            UpdatePaginationButtons();
        }

        private bool HasModuleProgress(ClassroomData room, string module)
        {
            if (room.students == null) return false;
            foreach (string sid in room.students)
            {
                if (!_allProgress.ContainsKey(sid)) continue;
                var prog = _allProgress[sid];
                if (prog.module_progress != null && prog.module_progress.ContainsKey(module)
                    && prog.module_progress[module].completed > 0)
                    return true;
            }
            return false;
        }

        private void RenderPage()
        {
            ClassroomsContainer.Children.Clear();
            if (_filteredClassrooms.Count == 0) { ShowEmptyMessage(); return; }

            int start = (_currentPage - 1) * PageSize;
            int end   = Math.Min(start + PageSize, _filteredClassrooms.Count);
            for (int i = start; i < end; i++)
                AddTableRow(_filteredClassrooms[i]);
        }

        private void UpdatePaginationButtons()
        {
            int total = Math.Max(1, (int)Math.Ceiling((double)_filteredClassrooms.Count / PageSize));
            Page1Btn.Visibility = total >= 1 ? Visibility.Visible : Visibility.Collapsed;
            Page2Btn.Visibility = total >= 2 ? Visibility.Visible : Visibility.Collapsed;
            Page3Btn.Visibility = total >= 3 ? Visibility.Visible : Visibility.Collapsed;

            var active   = (Style)FindResource("PageBtnActive");
            var inactive = (Style)FindResource("PageBtn");
            Page1Btn.Style = _currentPage == 1 ? active : inactive;
            Page2Btn.Style = _currentPage == 2 ? active : inactive;
            Page3Btn.Style = _currentPage == 3 ? active : inactive;

            PrevPageBtn.IsEnabled = _currentPage > 1;
            NextPageBtn.IsEnabled = _currentPage < total;
        }

        private void PrevPageBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPage > 1) { _currentPage--; RenderPage(); UpdatePaginationButtons(); }
        }

        private void NextPageBtn_Click(object sender, RoutedEventArgs e)
        {
            int total = (int)Math.Ceiling((double)_filteredClassrooms.Count / PageSize);
            if (_currentPage < total) { _currentPage++; RenderPage(); UpdatePaginationButtons(); }
        }

        private void PageBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int p))
            { _currentPage = p; RenderPage(); UpdatePaginationButtons(); }
        }

        private void SetActiveTab(Button active)
        {
            var aStyle = (Style)FindResource("TabActive");
            var iStyle = (Style)FindResource("TabInactive");
            FilterAllBtn.Style   = FilterAllBtn   == active ? aStyle : iStyle;
            FilterAlphaBtn.Style = FilterAlphaBtn == active ? aStyle : iStyle;
            FilterBasicBtn.Style = FilterBasicBtn == active ? aStyle : iStyle;
            FilterInterBtn.Style = FilterInterBtn == active ? aStyle : iStyle;
        }

        private void FilterAllBtn_Click(object sender, RoutedEventArgs e)   { _currentFilter = "all";   SetActiveTab(FilterAllBtn);   ApplyFilterAndRefresh(); }
        private void FilterAlphaBtn_Click(object sender, RoutedEventArgs e) { _currentFilter = "alpha"; SetActiveTab(FilterAlphaBtn); ApplyFilterAndRefresh(); }
        private void FilterBasicBtn_Click(object sender, RoutedEventArgs e) { _currentFilter = "basic"; SetActiveTab(FilterBasicBtn); ApplyFilterAndRefresh(); }
        private void FilterInterBtn_Click(object sender, RoutedEventArgs e) { _currentFilter = "inter"; SetActiveTab(FilterInterBtn); ApplyFilterAndRefresh(); }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _currentSearch = SearchBox.Text.Trim();
            ApplyFilterAndRefresh();
        }

        // ─────────────────────────────────────────────────────────────────
        //  TABLE ROW GENERATION
        // ─────────────────────────────────────────────────────────────────

        private void AddTableRow(ClassroomData room)
        {
            int studentCount = room.students?.Count ?? 0;

            var row = new Border
            {
                Background      = Brushes.White,
                BorderBrush     = new SolidColorBrush(Color.FromRgb(0xF3, 0xF4, 0xF6)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding         = new Thickness(0, 14, 0, 14),
                Cursor          = Cursors.Hand
            };

            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(310) });

            // Col 0: Classname + icon
            var namePanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var iconBox = new Border
            {
                Width = 32, Height = 32, CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(Color.FromRgb(0xEF, 0xF6, 0xFF)),
                Margin = new Thickness(10, 0, 10, 0)
            };
            iconBox.Child = new TextBlock { Text = "🏫", FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            namePanel.Children.Add(iconBox);
            namePanel.Children.Add(new TextBlock
            {
                Text = room.name, FontSize = 14, FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x11, 0x18, 0x27)),
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetColumn(namePanel, 0); g.Children.Add(namePanel);

            // Col 1: Enrolled Students (rounded light badge)
            var badgeBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF4, 0xF6)),
                CornerRadius = new CornerRadius(6),
                Width = 44, Height = 28,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            badgeBorder.Child = new TextBlock
            {
                Text = studentCount.ToString(),
                FontSize = 13, FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x11, 0x18, 0x27)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(badgeBorder, 1); g.Children.Add(badgeBorder);

            // Col 2: Action Buttons Row
            var actionsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(10, 0, 0, 0)
            };

            ClassroomData currentRoom = room;

            // + Add Student Button
            var addStudentBtn = new Button
            {
                Content = "+ Add Student",
                Style = (Style)FindResource("BlueRowBtn"),
                Margin = new Thickness(0, 0, 8, 0)
            };
            addStudentBtn.Click += (s, ev) => { ev.Handled = true; OpenAddStudentModal(currentRoom); };

            // Edit Button
            var editBtn = new Button
            {
                Content = "Edit",
                Style = (Style)FindResource("BlueRowBtn"),
                Width = 72,
                Margin = new Thickness(0, 0, 8, 0)
            };
            editBtn.Click += (s, ev) => { ev.Handled = true; OpenEditClassroomModal(currentRoom); };

            // Delete Button
            var deleteBtn = new Button
            {
                Content = "Delete",
                Style = (Style)FindResource("RedRowBtn"),
                Width = 72
            };
            deleteBtn.Click += (s, ev) => { ev.Handled = true; DeleteClassroom(currentRoom); };

            actionsPanel.Children.Add(addStudentBtn);
            actionsPanel.Children.Add(editBtn);
            actionsPanel.Children.Add(deleteBtn);

            Grid.SetColumn(actionsPanel, 2); g.Children.Add(actionsPanel);

            row.MouseLeftButtonDown += (s, ev) => { if (!ev.Handled) OpenClassroomDetails(currentRoom); };
            row.Child = g;
            ClassroomsContainer.Children.Add(row);
        }

        // ─────────────────────────────────────────────────────────────────
        //  ADD CLASSROOM (inline form)
        // ─────────────────────────────────────────────────────────────────

        private void AddClassroomBtn_Click(object sender, RoutedEventArgs e)
        {
            string name    = ClassNameInput.Text.Trim();
            string section = SectionInput.Text.Trim();
            string grade   = (GradeComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString()?.Replace("Grade ", "") ?? "";

            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(section) || string.IsNullOrEmpty(grade))
            { AddClassErrorLabel.Text = "Please fill in all fields."; return; }

            try
            {
                string path = FindClassroomsJsonPath();
                var classrooms = new Dictionary<string, ClassroomData>();
                if (File.Exists(path))
                    classrooms = jsonSerializer.Deserialize<Dictionary<string, ClassroomData>>(File.ReadAllText(path))
                                 ?? new Dictionary<string, ClassroomData>();

                int maxId = 0;
                foreach (var key in classrooms.Keys)
                    if (int.TryParse(key, out int id) && id > maxId) maxId = id;
                string newId = (maxId + 1).ToString();

                classrooms[newId] = new ClassroomData
                {
                    id = newId, name = name, grade_level = grade, section = section,
                    teacher_id = currentUser.id,
                    created_at = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.ffffff"),
                    students   = new List<string>()
                };
                File.WriteAllText(path, jsonSerializer.Serialize(classrooms));

                ClassNameInput.Text = ""; SectionInput.Text = ""; GradeComboBox.SelectedIndex = -1;
                AddClassErrorLabel.Text = "";
                LoadClassrooms();
            }
            catch (Exception ex) { AddClassErrorLabel.Text = $"Error: {ex.Message}"; }
        }

        // ─────────────────────────────────────────────────────────────────
        //  DELETE CLASSROOM
        // ─────────────────────────────────────────────────────────────────

        private void DeleteClassroom(ClassroomData room)
        {
            if (MessageBox.Show($"Delete '{room.name}'? This cannot be undone.", "Confirm Delete",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                string path = FindClassroomsJsonPath();
                if (!File.Exists(path)) return;
                var cls = jsonSerializer.Deserialize<Dictionary<string, ClassroomData>>(File.ReadAllText(path))
                          ?? new Dictionary<string, ClassroomData>();
                string key = cls.FirstOrDefault(kv => kv.Value.id == room.id).Key;
                if (key != null) { cls.Remove(key); File.WriteAllText(path, jsonSerializer.Serialize(cls)); LoadClassrooms(); }
            }
            catch (Exception ex) { MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        // ─────────────────────────────────────────────────────────────────
        //  ADD STUDENT MODAL
        // ─────────────────────────────────────────────────────────────────

        private void OpenAddStudentModal(ClassroomData room)
        {
            _activeAddStudentClassroom = room;
            AddStudentClassLabel.Text = $"Classroom: {room.name}";
            StudentNameInput.Text = "";
            AddStudentErrorLabel.Text = "";
            AddStudentModal.Visibility = Visibility.Visible;
        }

        private void CancelStudentBtn_Click(object sender, RoutedEventArgs e)
        {
            AddStudentModal.Visibility = Visibility.Collapsed;
        }

        private void SaveStudentBtn_Click(object sender, RoutedEventArgs e)
        {
            string name = StudentNameInput.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                AddStudentErrorLabel.Text = "Please enter student name.";
                return;
            }

            try
            {
                string studentsPath = FindStudentsJsonPath();
                string progressPath = FindStudentProgressJsonPath();
                string classroomsPath = FindClassroomsJsonPath();

                var students = new Dictionary<string, StudentData>();
                var progress = new Dictionary<string, ProgressDetail>();
                var classrooms = new Dictionary<string, ClassroomData>();

                if (File.Exists(studentsPath))
                    students = jsonSerializer.Deserialize<Dictionary<string, StudentData>>(File.ReadAllText(studentsPath)) ?? students;
                if (File.Exists(progressPath))
                    progress = jsonSerializer.Deserialize<Dictionary<string, ProgressDetail>>(File.ReadAllText(progressPath)) ?? progress;
                if (File.Exists(classroomsPath))
                    classrooms = jsonSerializer.Deserialize<Dictionary<string, ClassroomData>>(File.ReadAllText(classroomsPath)) ?? classrooms;

                // Find next student ID
                int maxStudentId = 0;
                foreach (var k in students.Keys)
                    if (int.TryParse(k, out int id) && id > maxStudentId) maxStudentId = id;
                string newStudentId = (maxStudentId + 1).ToString();

                // Add to students.json
                var newStudent = new StudentData
                {
                    id = newStudentId,
                    name = name,
                    classroom_id = _activeAddStudentClassroom.id,
                    enrolled_at = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.ffffff"),
                    is_active = true,
                    performance = new StudentPerformance
                    {
                        total_lessons_completed = 0,
                        average_score = 0,
                        modules_completed = new List<string>(),
                        last_activity = null
                    }
                };
                students[newStudentId] = newStudent;

                // Add to student_progress.json
                var newProgress = new ProgressDetail
                {
                    module_progress = new Dictionary<string, ModuleProgressItem>
                    {
                        { "alphabet", new ModuleProgressItem { completed = 0 } },
                        { "basic", new ModuleProgressItem { completed = 0 } },
                        { "intermediate", new ModuleProgressItem { completed = 0 } }
                    },
                    lessons_completed = new List<string>(),
                    total_score = 0,
                    total_lessons = 0,
                    last_activity = null
                };
                progress[newStudentId] = newProgress;

                // Add student ID to classrooms.json
                if (classrooms.ContainsKey(_activeAddStudentClassroom.id))
                {
                    if (classrooms[_activeAddStudentClassroom.id].students == null)
                        classrooms[_activeAddStudentClassroom.id].students = new List<string>();
                    classrooms[_activeAddStudentClassroom.id].students.Add(newStudentId);
                }

                // Save files
                File.WriteAllText(studentsPath, jsonSerializer.Serialize(students));
                File.WriteAllText(progressPath, jsonSerializer.Serialize(progress));
                File.WriteAllText(classroomsPath, jsonSerializer.Serialize(classrooms));

                AddStudentModal.Visibility = Visibility.Collapsed;
                LoadClassrooms();
            }
            catch (Exception ex)
            {
                AddStudentErrorLabel.Text = $"Error: {ex.Message}";
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  EDIT CLASSROOM MODAL
        // ─────────────────────────────────────────────────────────────────

        private void OpenEditClassroomModal(ClassroomData room)
        {
            _activeEditClassroom = room;
            EditClassNameInput.Text = room.name;
            EditSectionInput.Text = room.section;
            
            // Match grade level selection
            EditGradeComboBox.SelectedIndex = -1;
            for (int i = 0; i < EditGradeComboBox.Items.Count; i++)
            {
                if (EditGradeComboBox.Items[i] is ComboBoxItem item && item.Content.ToString() == room.grade_level)
                {
                    EditGradeComboBox.SelectedIndex = i;
                    break;
                }
            }
            EditClassErrorLabel.Text = "";
            EditClassroomModal.Visibility = Visibility.Visible;
        }

        private void CancelEditClassBtn_Click(object sender, RoutedEventArgs e)
        {
            EditClassroomModal.Visibility = Visibility.Collapsed;
        }

        private void SaveEditClassBtn_Click(object sender, RoutedEventArgs e)
        {
            string name = EditClassNameInput.Text.Trim();
            string section = EditSectionInput.Text.Trim();
            string grade = (EditGradeComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";

            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(section) || string.IsNullOrEmpty(grade))
            {
                EditClassErrorLabel.Text = "Please fill in all fields.";
                return;
            }

            try
            {
                string path = FindClassroomsJsonPath();
                if (!File.Exists(path)) return;

                var classrooms = jsonSerializer.Deserialize<Dictionary<string, ClassroomData>>(File.ReadAllText(path))
                                 ?? new Dictionary<string, ClassroomData>();

                if (classrooms.ContainsKey(_activeEditClassroom.id))
                {
                    classrooms[_activeEditClassroom.id].name = name;
                    classrooms[_activeEditClassroom.id].section = section;
                    classrooms[_activeEditClassroom.id].grade_level = grade;
                }

                File.WriteAllText(path, jsonSerializer.Serialize(classrooms));

                EditClassroomModal.Visibility = Visibility.Collapsed;
                LoadClassrooms();
            }
            catch (Exception ex)
            {
                EditClassErrorLabel.Text = $"Error: {ex.Message}";
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  CLASSROOM DETAILS (student list)
        // ─────────────────────────────────────────────────────────────────

        private void BackToClassroomsBtn_Click(object sender, RoutedEventArgs e) => ShowPanel("list");

        private void OpenClassroomDetails(ClassroomData room)
        {
            DetailedClassName.Text         = room.name;
            DetailedClassGradeSection.Text = $"Grade {room.grade_level} - {room.section}";
            DetailedClassStudentCount.Text = $"{room.students?.Count ?? 0} enrolled students";
            StudentsContainer.Children.Clear();
            ShowPanel("details");

            try
            {
                var allStudents = new Dictionary<string, StudentData>();
                var allProgress = new Dictionary<string, ProgressDetail>();
                string sp = FindStudentsJsonPath(), pp = FindStudentProgressJsonPath();
                if (File.Exists(sp)) allStudents = jsonSerializer.Deserialize<Dictionary<string, StudentData>>(File.ReadAllText(sp)) ?? allStudents;
                if (File.Exists(pp)) allProgress = jsonSerializer.Deserialize<Dictionary<string, ProgressDetail>>(File.ReadAllText(pp)) ?? allProgress;

                int rowIdx = 0;
                Color[] avatarColors = { Color.FromRgb(0x5B,0x6B,0xF8), Color.FromRgb(0x8B,0x5C,0xF6), Color.FromRgb(0x10,0xB9,0x81), Color.FromRgb(0xEC,0x48,0x99), Color.FromRgb(0xF5,0x9E,0x0B) };

                if (room.students != null)
                {
                    foreach (string sid in room.students)
                    {
                        if (!allStudents.ContainsKey(sid)) continue;
                        var student = allStudents[sid];
                        int a = 0, b = 0, c = 0;
                        if (allProgress.ContainsKey(sid) && allProgress[sid].module_progress != null)
                        {
                            var mp = allProgress[sid].module_progress;
                            if (mp.ContainsKey("alphabet"))    a = mp["alphabet"].completed;
                            if (mp.ContainsKey("basic"))       b = mp["basic"].completed;
                            if (mp.ContainsKey("intermediate"))c = mp["intermediate"].completed;
                        }
                        int total = a + b + c;
                        string enrolled = "N/A";
                        if (!string.IsNullOrEmpty(student.enrolled_at))
                            try { enrolled = DateTime.Parse(student.enrolled_at).ToString("MMM dd, yyyy"); } catch { enrolled = student.enrolled_at; }

                        Color av = avatarColors[rowIdx % avatarColors.Length];
                        var card = new Border
                        {
                            Background = Brushes.White, CornerRadius = new CornerRadius(12),
                            BorderThickness = new Thickness(1), BorderBrush = new SolidColorBrush(Color.FromRgb(0xE5,0xE7,0xEB)),
                            Margin = new Thickness(0,0,0,10), Padding = new Thickness(16,12,16,12), Cursor = Cursors.Hand
                        };
                        card.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 8, Color = Colors.Black, ShadowDepth = 0, Opacity = 0.05 };

                        StudentData cs = student; int ca = a, cb = b, cc = c;
                        card.MouseLeftButtonDown += (s, ev) =>
                        { try { ShowStudentDetailsModal(cs, ca, cb, cc); } catch (Exception ex) { MessageBox.Show(ex.ToString(), "Error"); } };

                        var cg = new Grid();
                        cg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
                        cg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        cg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
                        cg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
                        cg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
                        cg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });

                        var ava = new Border { Width=40, Height=40, CornerRadius=new CornerRadius(20), Background=new SolidColorBrush(Color.FromArgb(0x20,av.R,av.G,av.B)), BorderBrush=new SolidColorBrush(av), BorderThickness=new Thickness(2), VerticalAlignment=VerticalAlignment.Center };
                        ava.Child = new TextBlock { Text = student.name?.Length > 0 ? student.name[0].ToString().ToUpper() : "?", FontSize=17, FontWeight=FontWeights.Bold, Foreground=new SolidColorBrush(av), HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Center };
                        Grid.SetColumn(ava, 0); cg.Children.Add(ava);

                        var info = new StackPanel { VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(12,0,0,0) };
                        info.Children.Add(new TextBlock { Text=student.name, FontSize=14, FontWeight=FontWeights.Bold, Foreground=new SolidColorBrush(Color.FromRgb(0x11,0x18,0x27)), Margin=new Thickness(0,0,0,4) });
                        var prow = new StackPanel { Orientation=Orientation.Horizontal };
                        var pill = new Border { Background=new SolidColorBrush(student.is_active ? Color.FromRgb(0xD1,0xFA,0xE5):Color.FromRgb(0xF1,0xF5,0xF9)), CornerRadius=new CornerRadius(20), Padding=new Thickness(8,2,8,2), Margin=new Thickness(0,0,8,0) };
                        pill.Child = new TextBlock { Text=student.is_active?"● ACTIVE":"○ INACTIVE", FontSize=10, FontWeight=FontWeights.Bold, Foreground=new SolidColorBrush(student.is_active?Color.FromRgb(0x06,0x5F,0x46):Color.FromRgb(0x64,0x74,0x8B)) };
                        prow.Children.Add(pill);
                        prow.Children.Add(new TextBlock { Text=$"Enrolled {enrolled}", FontSize=11.5, Foreground=new SolidColorBrush(Color.FromRgb(0x6B,0x72,0x80)), VerticalAlignment=VerticalAlignment.Center });
                        info.Children.Add(prow);
                        Grid.SetColumn(info, 1); cg.Children.Add(info);

                        var prg = new StackPanel { VerticalAlignment=VerticalAlignment.Center };
                        var ph = new Grid { Margin=new Thickness(0,0,0,5) };
                        ph.Children.Add(new TextBlock { Text="Overall Progress", FontSize=11, Foreground=new SolidColorBrush(Color.FromRgb(0x6B,0x72,0x80)) });
                        ph.Children.Add(new TextBlock { Text=$"{total}/43", FontSize=11, FontWeight=FontWeights.Bold, Foreground=new SolidColorBrush(Color.FromRgb(0x3B,0x82,0xF6)), HorizontalAlignment=HorizontalAlignment.Right });
                        prg.Children.Add(ph);
                        var bar = new ProgressBar { Value=((double)total/43)*100, Height=6, Background=new SolidColorBrush(Color.FromRgb(0xE5,0xE7,0xEB)), Foreground=new SolidColorBrush(Color.FromRgb(0x3B,0x82,0xF6)), BorderThickness=new Thickness(0), Margin=new Thickness(0,0,0,4) };
                        bar.Resources.Add(typeof(Border), new Style(typeof(Border)){Setters={new Setter(Border.CornerRadiusProperty,new CornerRadius(3))}});
                        prg.Children.Add(bar);
                        prg.Children.Add(new TextBlock { Text=$"A:{a}  B:{b}  I:{c}", FontSize=10.5, Foreground=new SolidColorBrush(Color.FromRgb(0x6B,0x72,0x80)), HorizontalAlignment=HorizontalAlignment.Right });
                        Grid.SetColumn(prg, 3); cg.Children.Add(prg);

                        var arrow = new Border { Background=new SolidColorBrush(Color.FromArgb(0x15,av.R,av.G,av.B)), CornerRadius=new CornerRadius(8), Width=32, Height=32, VerticalAlignment=VerticalAlignment.Center, HorizontalAlignment=HorizontalAlignment.Center };
                        arrow.Child = new TextBlock { Text="→", FontSize=15, FontWeight=FontWeights.Bold, Foreground=new SolidColorBrush(av), HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Center };
                        Grid.SetColumn(arrow, 5); cg.Children.Add(arrow);

                        card.Child = cg;
                        StudentsContainer.Children.Add(card);
                        rowIdx++;
                    }
                }

                if (rowIdx == 0)
                    StudentsContainer.Children.Add(new TextBlock { Text="No students enrolled in this classroom.", FontSize=14, Foreground=new SolidColorBrush(Color.FromRgb(0x6B,0x72,0x80)), HorizontalAlignment=HorizontalAlignment.Center, Margin=new Thickness(0,40,0,0) });
            }
            catch (Exception ex)
            {
                StudentsContainer.Children.Add(new TextBlock { Text=$"Error: {ex.Message}", FontSize=13, Foreground=Brushes.Tomato, HorizontalAlignment=HorizontalAlignment.Center, Margin=new Thickness(0,20,0,0) });
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  STUDENT PROGRESS / LESSON / PRACTICE
        // ─────────────────────────────────────────────────────────────────

        private void ShowStudentDetailsModal(StudentData student, int alphaComp, int basicComp, int interComp)
        {
            _activeStudentId = student?.id;
            savedAlphaComp = alphaComp; savedBasicComp = basicComp; savedInterComp = interComp;
            ProgressSummaryTitle.Text = $"Progress Summary: {student?.name}";

            int total = alphaComp + basicComp + interComp;
            SkillLevelText.Text = total == 0 ? "New Explorer" : total < 10 ? "Beginner Signer" : total < 25 ? "Intermediate Communicator" : total < 40 ? "Advanced Signer" : "FSL Master";

            AlphaProgressBar.Value = (alphaComp / 26.0) * 100.0;
            if (alphaComp == 0)      { AlphaStatusText.Text=$"Not Started (0/26)";       AlphaStatusText.Foreground=new SolidColorBrush(Color.FromRgb(0x94,0xA3,0xB8)); AlphaStatusIcon.Text="📖"; }
            else if (alphaComp < 26) { AlphaStatusText.Text=$"Learning ({alphaComp}/26)";AlphaStatusText.Foreground=new SolidColorBrush(Color.FromRgb(0xF5,0x9E,0x0B)); AlphaStatusIcon.Text="⏳"; }
            else                     { AlphaStatusText.Text="Completed (26/26)";          AlphaStatusText.Foreground=new SolidColorBrush(Color.FromRgb(0x10,0xB9,0x81)); AlphaStatusIcon.Text="✅"; }

            BasicProgressBar.Value = (basicComp / 10.0) * 100.0;
            if (basicComp == 0)      { BasicStatusText.Text="Not Started (0/10)";        BasicStatusText.Foreground=new SolidColorBrush(Color.FromRgb(0x94,0xA3,0xB8)); BasicStatusIcon.Text="📖"; }
            else if (basicComp < 10) { BasicStatusText.Text=$"Learning ({basicComp}/10)";BasicStatusText.Foreground=new SolidColorBrush(Color.FromRgb(0xF5,0x9E,0x0B)); BasicStatusIcon.Text="⏳"; }
            else                     { BasicStatusText.Text="Completed (10/10)";          BasicStatusText.Foreground=new SolidColorBrush(Color.FromRgb(0x10,0xB9,0x81)); BasicStatusIcon.Text="✅"; }

            InterProgressBar.Value = (interComp / 7.0) * 100.0;
            if (interComp == 0)      { InterStatusText.Text="Not Started (0/7)";         InterStatusText.Foreground=new SolidColorBrush(Color.FromRgb(0x94,0xA3,0xB8)); InterStatusIcon.Text="📖"; }
            else if (interComp < 7)  { InterStatusText.Text=$"Learning ({interComp}/7)"; InterStatusText.Foreground=new SolidColorBrush(Color.FromRgb(0xF5,0x9E,0x0B)); InterStatusIcon.Text="⏳"; }
            else                     { InterStatusText.Text="Completed (7/7)";            InterStatusText.Foreground=new SolidColorBrush(Color.FromRgb(0x10,0xB9,0x81)); InterStatusIcon.Text="✅"; }

            ShowPanel("progress");
        }

        private void BackToStudentListBtn_Click(object sender, RoutedEventArgs e) => ShowPanel("details");
        private void BackToProgressBtn_Click(object sender, RoutedEventArgs e) => ShowPanel("progress");
        private void BackToLessonBtn_Click(object sender, RoutedEventArgs e)   { StopPracticeSession(); ShowPanel("progress"); }

        private void AlphaCard_Click(object sender, MouseButtonEventArgs e) => StartAlphaPractice();
        private void BasicCard_Click(object sender, MouseButtonEventArgs e)  => StartBasicPractice();
        private void InterCard_Click(object sender, MouseButtonEventArgs e)  => StartInterPractice();

        private void AlphaPracticeBtn_Click(object sender, RoutedEventArgs e) => StartAlphaPractice();
        private void BasicPracticeBtn_Click(object sender, RoutedEventArgs e)  => StartBasicPractice();
        private void InterPracticeBtn_Click(object sender, RoutedEventArgs e)  => StartInterPractice();

        private void StartAlphaPractice() => StartPracticeSession("Alphabet (A-Z)", new List<string>{"A","B","C","D","E","F","G","H","I","J","K","L","M","N","O","P","Q","R","S","T","U","V","W","X","Y","Z"});
        private void StartBasicPractice() => StartPracticeSession("Basic Words",   new List<string>{"HELLO","THANK YOU","PLEASE","SORRY","YES","NO","HELP","GOOD","BAD","LOVE"});
        private void StartInterPractice() => StartPracticeSession("Intermediate Words", new List<string>{"FAMILY","SCHOOL","FRIEND","WATER","FOOD","WORK","LEARN"});

        private void StartPracticeSession(string moduleName, List<string> signs)
        {
            _practiceModuleName = moduleName;
            _practiceSigns = signs;
            _practiceLevelIndex = 0;

            StopPracticeSession();
            ShowPanel("practice");
            LoadCurrentPracticeLevel();
        }

        private void LoadCurrentPracticeLevel()
        {
            if (_practiceLevelIndex < 0 || _practiceLevelIndex >= _practiceSigns.Count) return;

            string sign = _practiceSigns[_practiceLevelIndex];
            TargetSignLargeText.Text = sign;
            VisualAidText.Text = $"Displaying reference model animations for '{sign}'";

            // Level header
            string modUpper = _practiceModuleName.ToUpper();
            PracticeLevelHeader.Text = $"{modUpper} PRACTICE CARD: LEVEL NO. {_practiceLevelIndex + 1} — LETTER '{sign}'";

            // Guides
            string guide = "";
            if (_practiceModuleName.Contains("Alphabet"))
            {
                if (FslGuides.ContainsKey(sign)) guide = FslGuides[sign];
            }
            else if (_practiceModuleName.Contains("Basic"))
            {
                if (BasicGuides.ContainsKey(sign)) guide = BasicGuides[sign];
            }

            if (string.IsNullOrEmpty(guide))
            {
                guide = $"Form the sign for '{sign}' clearly in front of the camera.";
            }
            FingerGuideText.Text = guide;

            // Reset overlays & buttons
            ProceedNextLevelBtn.IsEnabled = false;
            ProceedNextLevelBtnIcon.Text = "⏳";
            ProceedNextLevelBtnText.Text = "Waiting for 50% accuracy...";

            // Load visual aid candidates (video or image)
            string foundVideoPath = null;
            string foundImagePath = null;
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string rootDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDir, "..", "..", "..", ".."));
                if (!System.IO.Directory.Exists(rootDir) || !System.IO.File.Exists(System.IO.Path.Combine(rootDir, "frontend", "FSLearnUI", "FSLearnUI.csproj")))
                {
                    rootDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDir, "..", "..", ".."));
                }

                string[] videoCandidates = {
                    System.IO.Path.Combine(baseDir, "Assets", "videos", $"{sign}.mp4"),
                    System.IO.Path.Combine(rootDir, "frontend", "FSLearnUI", "Assets", "videos", $"{sign}.mp4"),
                    System.IO.Path.Combine(rootDir, "backend", "img", $"{sign}.mp4"),
                    System.IO.Path.Combine(rootDir, "Assets", "videos", $"{sign}.mp4")
                };

                string[] imageCandidates = {
                    System.IO.Path.Combine(baseDir, "Assets", "images", $"{sign}.png"),
                    System.IO.Path.Combine(baseDir, "Assets", "images", $"{sign}.jpg"),
                    System.IO.Path.Combine(rootDir, "frontend", "FSLearnUI", "Assets", "images", $"{sign}.png"),
                    System.IO.Path.Combine(rootDir, "frontend", "FSLearnUI", "Assets", "images", $"{sign}.jpg"),
                    System.IO.Path.Combine(rootDir, "backend", "img", $"{sign}.png"),
                    System.IO.Path.Combine(rootDir, "backend", "img", $"{sign}.jpg"),
                    System.IO.Path.Combine(rootDir, "Assets", "images", $"{sign}.png"),
                    System.IO.Path.Combine(rootDir, "Assets", "images", $"{sign}.jpg")
                };

                foreach (var vp in videoCandidates)
                {
                    if (System.IO.File.Exists(vp)) { foundVideoPath = vp; break; }
                }

                foreach (var ip in imageCandidates)
                {
                    if (System.IO.File.Exists(ip)) { foundImagePath = ip; break; }
                }
            }
            catch { }

            VisualAidVideo.Stop();

            if (foundVideoPath != null)
            {
                VisualAidVideo.Source = new Uri(foundVideoPath, UriKind.Absolute);
                VisualAidVideo.Visibility = Visibility.Visible;
                VisualAidImage.Visibility = Visibility.Collapsed;
                VisualAidFallback.Visibility = Visibility.Collapsed;
                VisualAidVideo.Play();
            }
            else if (foundImagePath != null)
            {
                try
                {
                    var bitmap = new System.Windows.Media.Imaging.BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(foundImagePath, UriKind.Absolute);
                    bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                    bitmap.EndInit();

                    VisualAidVideo.Visibility = Visibility.Collapsed;
                    VisualAidImage.Source = bitmap;
                    VisualAidImage.Visibility = Visibility.Visible;
                    VisualAidFallback.Visibility = Visibility.Collapsed;
                }
                catch
                {
                    VisualAidVideo.Visibility = Visibility.Collapsed;
                    VisualAidImage.Visibility = Visibility.Collapsed;
                    VisualAidFallback.Visibility = Visibility.Visible;
                }
            }
            else
            {
                VisualAidVideo.Visibility = Visibility.Collapsed;
                VisualAidImage.Visibility = Visibility.Collapsed;
                VisualAidFallback.Visibility = Visibility.Visible;
            }

            if (!practiceConnected)
            {
                PracticeOfflineOverlay.Visibility = Visibility.Visible;
                CameraStatusText.Text = "Press Start to begin";
                PracticeAddLog($"Starting Level {_practiceLevelIndex + 1}: '{sign}'...");
                ThreadPool.QueueUserWorkItem(_ => PracticeConnect());
            }
            else
            {
                PracticeOfflineOverlay.Visibility = Visibility.Collapsed;
                PracticeAddLog($"Starting Level {_practiceLevelIndex + 1} (Seamless): '{sign}'...");
            }
        }

        private void VisualAidVideo_MediaEnded(object sender, RoutedEventArgs e)
        {
            VisualAidVideo.Position = TimeSpan.Zero;
            VisualAidVideo.Play();
        }

        private void ProceedNextLevelBtn_Click(object sender, RoutedEventArgs e)
        {
            _practiceLevelIndex++;
            if (_practiceLevelIndex < _practiceSigns.Count)
            {
                LoadCurrentPracticeLevel();
            }
            else
            {
                StopPracticeSession();
                MessageBox.Show($"Congratulations! You have completed all levels in {_practiceModuleName}!", "Module Completed", MessageBoxButton.OK, MessageBoxImage.Information);
                RecordProgressAndReturn();
            }
        }

        private void ActivateAIReaderBtn_Click(object sender, RoutedEventArgs e)
        {
            string txt = TargetSignLargeText.Text;
            PracticeAddLog($"[AI Voice] Speaking: \"{txt}\"");
            try
            {
                var synth = new System.Speech.Synthesis.SpeechSynthesizer();
                synth.SpeakAsync(txt);
            }
            catch {}
        }

        private void PracticeStopBtn_Click(object sender, RoutedEventArgs e)
        {
            StopPracticeSession();
            RecordProgressAndReturn();
        }

        private void RecordProgressAndReturn()
        {
            try
            {
                string moduleKey = "";
                if (_practiceModuleName.Contains("Alphabet"))      moduleKey = "alphabet";
                else if (_practiceModuleName.Contains("Basic"))    moduleKey = "basic";
                else if (_practiceModuleName.Contains("Inter"))    moduleKey = "intermediate";

                if (!string.IsNullOrEmpty(moduleKey))
                {
                    string progressPath = FindStudentProgressJsonPath();
                    if (File.Exists(progressPath))
                    {
                        var progress = jsonSerializer.Deserialize<Dictionary<string, ProgressDetail>>(File.ReadAllText(progressPath))
                                      ?? new Dictionary<string, ProgressDetail>();

                        if (!string.IsNullOrEmpty(_activeStudentId) && progress.ContainsKey(_activeStudentId))
                        {
                            var details = progress[_activeStudentId];
                            if (details.module_progress == null)
                                details.module_progress = new Dictionary<string, ModuleProgressItem>();

                            if (!details.module_progress.ContainsKey(moduleKey))
                                details.module_progress[moduleKey] = new ModuleProgressItem { completed = 0 };

                            if (_practiceLevelIndex > details.module_progress[moduleKey].completed)
                            {
                                details.module_progress[moduleKey].completed = _practiceLevelIndex;
                                File.WriteAllText(progressPath, jsonSerializer.Serialize(progress));

                                if (moduleKey == "alphabet")          savedAlphaComp = _practiceLevelIndex;
                                else if (moduleKey == "basic")        savedBasicComp = _practiceLevelIndex;
                                else if (moduleKey == "intermediate") savedInterComp = _practiceLevelIndex;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error recording progress: {ex.Message}", "Progress Record Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            LoadClassrooms();

            if (!string.IsNullOrEmpty(_activeStudentId) && _allStudents.ContainsKey(_activeStudentId))
            {
                var student = _allStudents[_activeStudentId];
                ShowStudentDetailsModal(student, savedAlphaComp, savedBasicComp, savedInterComp);
            }
            else
            {
                ShowPanel("details");
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  PRACTICE SESSION (TCP / Camera)
        // ─────────────────────────────────────────────────────────────────

        private void PracticeConnect()
        {
            bool connected = false;
            try
            {
                practiceTcpClient = new TcpClient();
                practiceTcpClient.Connect("127.0.0.1", 5005);
                connected = true;
            }
            catch (SocketException)
            {
                Dispatcher.Invoke(() => {
                    PracticeAddLog("Starting gesture server (wait 15-20s)...");
                    CameraStatusText.Text = "Starting gesture server (wait 15-20s)...";
                });
                LaunchPythonServer();
                for (int i = 0; i < 30; i++)
                {
                    Thread.Sleep(1000);
                    try
                    {
                        practiceTcpClient = new TcpClient();
                        practiceTcpClient.Connect("127.0.0.1", 5005);
                        connected = true;
                        break;
                    }
                    catch (SocketException)
                    {
                        int r = 30 - i;
                        Dispatcher.Invoke(() => {
                            PracticeAddLog($"Waiting... ({r}s)");
                            CameraStatusText.Text = $"Connecting... ({r}s)";
                        });
                    }
                }
            }

            if (!connected)
            {
                Dispatcher.Invoke(() => {
                    PracticeAddLog("ERROR: Could not connect to gesture server.");
                    CameraStatusText.Text = "Connection failed. Is the server running?";
                });
                return;
            }

            try
            {
                practiceStream = practiceTcpClient.GetStream();
                practiceConnected = true;
                practiceReceiveThread = new Thread(PracticeReceiveLoop) { IsBackground = true };
                practiceReceiveThread.Start();
                byte[] cmd = Encoding.UTF8.GetBytes("{\"action\":\"start\"}\n");
                practiceStream.Write(cmd, 0, cmd.Length);
                Dispatcher.Invoke(() => {
                    practiceCameraOn = true;
                    PracticeOfflineOverlay.Visibility = Visibility.Collapsed;
                    PracticeAddLog("Camera started — perform a sign!");
                });
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() => PracticeAddLog($"Error starting camera stream: {ex.Message}"));
            }
        }

        private void PracticeReceiveLoop()
        {
            byte[] hdr = new byte[8];
            try
            {
                while (practiceConnected && practiceStream != null)
                {
                    PracticeReadExact(hdr, 8);
                    int metaLen = (hdr[0] << 24) | (hdr[1] << 16) | (hdr[2] << 8) | hdr[3];
                    int jpegLen = (hdr[4] << 24) | (hdr[5] << 16) | (hdr[6] << 8) | hdr[7];
                    if (metaLen <= 0 || jpegLen <= 0 || metaLen > 1_000_000 || jpegLen > 10_000_000)
                        throw new Exception($"Invalid frame: meta={metaLen} jpeg={jpegLen}");

                    byte[] mb = new byte[metaLen];
                    PracticeReadExact(mb, metaLen);
                    string json = Encoding.UTF8.GetString(mb);

                    byte[] jb = new byte[jpegLen];
                    PracticeReadExact(jb, jpegLen);

                    BitmapImage frame;
                    using (var ms = new System.IO.MemoryStream(jb))
                    {
                        frame = new BitmapImage();
                        frame.BeginInit();
                        frame.CacheOption = BitmapCacheOption.OnLoad;
                        frame.StreamSource = ms;
                        frame.EndInit();
                        frame.Freeze();
                    }

                    var meta = jsonSerializer.Deserialize<GestureMetadata>(json);
                    Dispatcher.Invoke(() => {
                        if (!practiceConnected) return;

                        PracticeCameraImage.Source = frame;

                        string target = TargetSignLargeText.Text;
                        bool isMatch = !string.IsNullOrEmpty(meta.prediction) &&
                                       meta.prediction.Equals(target, StringComparison.OrdinalIgnoreCase);

                        double displayConf = isMatch ? meta.confidence : 0.0;
                        double percent = displayConf * 100.0;

                        AccuracyBadgeText.Text = $"Real-time Detection Accuracy: {percent:F1}%";

                        if (isMatch && meta.confidence >= 0.50)
                        {
                            AccuracyBadgeBorder.Background = new SolidColorBrush(Color.FromRgb(0xDC, 0xFE, 0xEB)); // light green
                            AccuracyBadgeText.Foreground = new SolidColorBrush(Color.FromRgb(0x06, 0x5F, 0x46)); // dark green
                            AccuracyBadgeIcon.Text = "✅";

                            ProceedNextLevelBtnText.Text = $"Success ({percent:F1}%)! Proceed to Next Lesson Level →";
                            ProceedNextLevelBtnIcon.Text = "⭐";
                            ProceedNextLevelBtn.IsEnabled = true;
                        }
                        else
                        {
                            AccuracyBadgeBorder.Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF4, 0xF6)); // gray
                            AccuracyBadgeText.Foreground = new SolidColorBrush(Color.FromRgb(0x37, 0x41, 0x51)); // dark text
                            AccuracyBadgeIcon.Text = "📊";
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() => {
                    if (practiceConnected) PracticeAddLog($"Stream error: {ex.Message}");
                });
            }
        }

        private void PracticeReadExact(byte[] buf, int size)
        {
            int off = 0;
            while (off < size)
            {
                int r = practiceStream.Read(buf, off, size - off);
                if (r <= 0) throw new Exception("Stream ended");
                off += r;
            }
        }

        private void LaunchPythonServer()
        {
            try
            {
                string script = FindGestureServerScript();
                if (script == null) return;
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = @"C:\Users\dexte\AppData\Local\Programs\Python\Python311\python.exe",
                    Arguments = $"\"{script}\"",
                    WorkingDirectory = System.IO.Path.GetDirectoryName(script),
                    UseShellExecute = true,
                    CreateNoWindow = false
                };
                if (!System.IO.File.Exists(psi.FileName)) psi.FileName = "python";
                System.Diagnostics.Process.Start(psi);
            }
            catch { }
        }

        private string FindGestureServerScript()
        {
            string b = AppDomain.CurrentDomain.BaseDirectory;
            string[] c = {
                System.IO.Path.Combine(b, "gesture_server.py"),
                System.IO.Path.Combine(b, "..", "gesture_server.py"),
                System.IO.Path.Combine(b, "..", "..", "gesture_server.py"),
                System.IO.Path.Combine(b, "..", "..", "..", "gesture_server.py"),
                System.IO.Path.Combine(b, "..", "..", "..", "..", "backend", "gesture_server.py"),
                @"C:\Users\dexte\Documents\GitHub\FSLearn\backend\gesture_server.py"
            };
            foreach (var p in c) if (System.IO.File.Exists(p)) return System.IO.Path.GetFullPath(p);
            return null;
        }

        private void StopPracticeSession()
        {
            practiceConnected = false;
            practiceCameraOn = false;
            try
            {
                if (practiceStream != null)
                {
                    byte[] cmd = Encoding.UTF8.GetBytes("{\"action\":\"stop\"}\n");
                    practiceStream.Write(cmd, 0, cmd.Length);
                }
            }
            catch { }
            try { practiceTcpClient?.Close(); } catch { }

            Dispatcher.Invoke(() => {
                PracticeCameraImage.Source = null;
                PracticeOfflineOverlay.Visibility = Visibility.Visible;
                CameraStatusText.Text = "Processing tracking keypoints frame stream...";
                ProceedNextLevelBtn.IsEnabled = false;
                ProceedNextLevelBtnIcon.Text = "⏳";
                ProceedNextLevelBtnText.Text = "Waiting for 50% accuracy...";
                try
                {
                    VisualAidVideo.Stop();
                    VisualAidVideo.Source = null;
                    VisualAidImage.Source = null;
                }
                catch { }
            });
        }

        private void PracticeAddLog(string msg)
        {
            // Session logs can go to console or diagnostic log
        }

        // ─────────────────────────────────────────────────────────────────
        //  PANEL SWITCHING
        // ─────────────────────────────────────────────────────────────────

        private void ShowPanel(string panel)
        {
            ClassroomsListScroll.Visibility  = panel=="list"     ? Visibility.Visible : Visibility.Collapsed;
            ClassroomDetailsPanel.Visibility = panel=="details"  ? Visibility.Visible : Visibility.Collapsed;
            StudentProgressPanel.Visibility  = panel=="progress" ? Visibility.Visible : Visibility.Collapsed;
            PracticeSessionPanel.Visibility  = panel=="practice" ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UserControl_Unloaded(object sender, RoutedEventArgs e) => StopPracticeSession();

        // ─────────────────────────────────────────────────────────────────
        //  PATH HELPERS
        // ─────────────────────────────────────────────────────────────────

        private string FindStudentsJsonPath()
        {
            string b=AppDomain.CurrentDomain.BaseDirectory;
            string[] p={Path.Combine(b,"data","students.json"),Path.Combine(b,"..","data","students.json"),Path.Combine(b,"..","..","data","students.json"),Path.Combine(b,"..","..","..","data","students.json"),Path.Combine(b,"..","..","..","..","backend","data","students.json"),@"C:\Users\dexte\Documents\GitHub\FSLearn\backend\data\students.json"};
            foreach (var x in p) if (File.Exists(x)) return Path.GetFullPath(x); return p[0];
        }

        private string FindStudentProgressJsonPath()
        {
            string b=AppDomain.CurrentDomain.BaseDirectory;
            string[] p={Path.Combine(b,"data","student_progress.json"),Path.Combine(b,"..","data","student_progress.json"),Path.Combine(b,"..","..","data","student_progress.json"),Path.Combine(b,"..","..","..","data","student_progress.json"),Path.Combine(b,"..","..","..","..","backend","data","student_progress.json"),@"C:\Users\dexte\Documents\GitHub\FSLearn\backend\data\student_progress.json"};
            foreach (var x in p) if (File.Exists(x)) return Path.GetFullPath(x); return p[0];
        }

        private string FindClassroomsJsonPath()
        {
            string b=AppDomain.CurrentDomain.BaseDirectory;
            string[] p={Path.Combine(b,"data","classrooms.json"),Path.Combine(b,"..","data","classrooms.json"),Path.Combine(b,"..","..","data","classrooms.json"),Path.Combine(b,"..","..","..","data","classrooms.json"),Path.Combine(b,"..","..","..","..","backend","data","classrooms.json"),@"C:\Users\dexte\Documents\GitHub\FSLearn\backend\data\classrooms.json"};
            foreach (var x in p) if (File.Exists(x)) return Path.GetFullPath(x); return p[0];
        }
    }

    public class ClassroomData
    {
        public string id { get; set; }
        public string name { get; set; }
        public string grade_level { get; set; }
        public string section { get; set; }
        public int teacher_id { get; set; }
        public string created_at { get; set; }
        public List<string> students { get; set; }
    }

    public class StudentData
    {
        public string id { get; set; }
        public string name { get; set; }
        public string classroom_id { get; set; }
        public string enrolled_at { get; set; }
        public bool is_active { get; set; }
        public StudentPerformance performance { get; set; }
    }

    public class StudentPerformance
    {
        public int total_lessons_completed { get; set; }
        public double average_score { get; set; }
        public List<string> modules_completed { get; set; }
        public string last_activity { get; set; }
    }

    public class ModuleProgressItem
    {
        public int completed { get; set; }
    }

    public class ProgressDetail
    {
        public Dictionary<string, ModuleProgressItem> module_progress { get; set; }
        public List<string> lessons_completed { get; set; }
        public double total_score { get; set; }
        public int total_lessons { get; set; }
        public string last_activity { get; set; }
    }
}
