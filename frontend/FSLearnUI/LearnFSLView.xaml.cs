using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FSLearnUI
{
    public partial class LearnFSLView : UserControl
    {
        public Action<string, string> OnStartLesson { get; set; }

        private string activeModule;
        private string activeLessonTitle;
        private string activeDescription;

        private List<LessonItem> activeLessonsList = new List<LessonItem>();
        private int activeLessonIndex = -1;

        public LearnFSLView()
        {
            InitializeComponent();
        }

        private void AlphabetBtn_Click(object sender, RoutedEventArgs e)
        {
            LoadModule("alphabet");
        }

        private void BasicBtn_Click(object sender, RoutedEventArgs e)
        {
            LoadModule("basic");
        }

        private void IntermediateBtn_Click(object sender, RoutedEventArgs e)
        {
            LoadModule("intermediate");
        }

        private void LoadModule(string module)
        {
            SelectionGrid.Visibility = Visibility.Collapsed;
            LessonsStack.Visibility = Visibility.Visible;
            BackBtn.Visibility = Visibility.Visible;
            BackToLessonsBtnHeader.Visibility = Visibility.Collapsed;

            LessonsStack.Children.Clear();

            string title = "";
            string icon = "";
            Brush accentColor = Brushes.Blue;
            List<LessonItem> lessons = new List<LessonItem>();
            activeLessonsList = lessons;

            if (module == "alphabet")
            {
                title = "Alphabet Module";
                icon = "🔤";
                accentColor = new SolidColorBrush(Color.FromRgb(0x4A, 0x9E, 0xFF)); // Light Blue

                for (char c = 'A'; c <= 'Z'; c++)
                {
                    lessons.Add(new LessonItem
                    {
                        Title = $"Letter {c}",
                        Description = $"Learn how to sign the letter {c} in Filipino Sign Language."
                    });
                }
            }
            else if (module == "basic")
            {
                title = "Basic Module";
                icon = "👋";
                accentColor = new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50)); // Green

                string[,] items = {
                    { "Hello", "Learn the sign for greeting" },
                    { "Thank You", "Learn the sign for expressing gratitude" },
                    { "Please", "Learn the sign for making requests" },
                    { "Yes", "Learn the sign for agreement" },
                    { "No", "Learn the sign for disagreement" },
                    { "Help", "Learn the sign for assistance" },
                    { "Good", "Learn the sign for positive" },
                    { "Bad", "Learn the sign for negative" },
                    { "Love", "Learn the sign for love" },
                    { "Friend", "Learn the sign for friend" }
                };

                for (int i = 0; i < items.GetLength(0); i++)
                {
                    lessons.Add(new LessonItem { Title = items[i, 0], Description = items[i, 1] });
                }
            }
            else if (module == "intermediate")
            {
                title = "Intermediate Module";
                icon = "📚";
                accentColor = new SolidColorBrush(Color.FromRgb(0xF4, 0x43, 0x36)); // Red

                string[,] items = {
                    { "How are you?", "Learn to ask about well-being" },
                    { "I am fine", "Learn to respond about well-being" },
                    { "What is your name?", "Learn to ask for names" },
                    { "My name is...", "Learn to introduce yourself" },
                    { "Where is...", "Learn to ask for locations" },
                    { "I need help", "Learn to ask for assistance" },
                    { "Thank you very much", "Express deep gratitude" }
                };

                for (int i = 0; i < items.GetLength(0); i++)
                {
                    lessons.Add(new LessonItem { Title = items[i, 0], Description = items[i, 1] });
                }
            }

            ModuleTitleText.Text = title;
            ModuleIconText.Text = icon;

            // Generate rows
            int idx = 1;
            foreach (var lesson in lessons)
            {
                var rowBorder = new Border
                {
                    Background = Brushes.White,
                    CornerRadius = new CornerRadius(10),
                    BorderThickness = new Thickness(1),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                    Margin = new Thickness(0, 0, 0, 10),
                    Padding = new Thickness(15, 12, 15, 12)
                };

                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });  // Index
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Info
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });  // Checkbox
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) }); // Button

                // Index Label
                var idxLabel = new TextBlock
                {
                    Text = $"{idx}.",
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    Foreground = accentColor,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(idxLabel, 0);
                grid.Children.Add(idxLabel);

                // Text Info (Title & Desc)
                var infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var titleText = new TextBlock
                {
                    Text = lesson.Title,
                    FontSize = 16,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x0F, 0x17, 0x2A)),
                    Margin = new Thickness(0, 0, 0, 2)
                };
                var descText = new TextBlock
                {
                    Text = lesson.Description,
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B))
                };
                infoStack.Children.Add(titleText);
                infoStack.Children.Add(descText);
                Grid.SetColumn(infoStack, 1);
                grid.Children.Add(infoStack);

                // Checkbox Checkmark Icon
                var checkText = new TextBlock
                {
                    Text = "✓",
                    FontSize = 20,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x10, 0xB9, 0x81)),
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Grid.SetColumn(checkText, 2);
                grid.Children.Add(checkText);

                // Start Button
                var startBtn = new Button
                {
                    Content = "Learn",
                    Height = 30,
                    Background = accentColor,
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.Bold,
                    BorderThickness = new Thickness(0),
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                startBtn.Resources.Add(typeof(Border), new Style(typeof(Border))
                {
                    Setters = { new Setter(Border.CornerRadiusProperty, new CornerRadius(6)) }
                });

                string currentModule = module;
                string currentTitle = lesson.Title;
                string currentDesc = lesson.Description;
                startBtn.Click += (s, ev) =>
                {
                    ShowLessonDetail(currentModule, currentTitle, currentDesc);
                };

                Grid.SetColumn(startBtn, 3);
                grid.Children.Add(startBtn);

                rowBorder.Child = grid;
                LessonsStack.Children.Add(rowBorder);

                idx++;
            }
        }

        private void ShowLessonDetail(string module, string title, string description)
        {
            activeModule = module;
            activeLessonTitle = title;
            activeDescription = description;

            LessonsStack.Visibility = Visibility.Collapsed;
            LessonDetailGrid.Visibility = Visibility.Visible;
            BackBtn.Visibility = Visibility.Collapsed; // Hide modules back button while in detail

            LessonDetailTitle.Text = title;
            LessonDetailDesc.Text = description;

            // Track index for the "Next" and "Prev" button logic
            activeLessonIndex = activeLessonsList.FindIndex(l => l.Title == title);
            PrevBtn.Visibility = (activeLessonIndex > 0)
                ? Visibility.Visible
                : Visibility.Collapsed;
            
            // Next button is always visible (either "Next" or "Finish")
            NextBtn.Visibility = Visibility.Visible;

            if (activeLessonIndex == activeLessonsList.Count - 1)
            {
                NextBtn.Content = "Finish";
                NextBtn.Background = new SolidColorBrush(Color.FromRgb(0x4A, 0xDE, 0x80)); // Bright green (#4ADE80)
                NextBtn.Foreground = new SolidColorBrush(Color.FromRgb(0x0F, 0x17, 0x2A)); // Dark Slate (#0F172A)
            }
            else
            {
                NextBtn.Content = "Next";
                NextBtn.Background = new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA)); // Theme blue (#60A5FA)
                NextBtn.Foreground = Brushes.White;
            }

            BackToLessonsBtnHeader.Visibility = Visibility.Visible;

            // Load instructions and visual guide
            string sign = GetTargetSign(title);
            LessonInstructionsText.Text = GetInstructionsForSign(sign);

            string baseDir = "";
            string rootDir = "";
            string foundVideoPath = null;
            string foundImagePath = null;

            try
            {
                // Determine if a video or image file exists in local Assets or backend/img directories
                baseDir = AppDomain.CurrentDomain.BaseDirectory;
                rootDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDir, "..", "..", "..", ".."));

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
                    if (System.IO.File.Exists(vp))
                    {
                        foundVideoPath = vp;
                        break;
                    }
                }

                foreach (var ip in imageCandidates)
                {
                    if (System.IO.File.Exists(ip))
                    {
                        foundImagePath = ip;
                        break;
                    }
                }

                // Stop any current video playback before loading a new one
                GestureVideo.Stop();

                if (foundVideoPath != null)
                {
                    // Play Video
                    GestureVideo.Source = new Uri(foundVideoPath, UriKind.Absolute);
                    GestureVideo.Visibility = Visibility.Visible;
                    GestureImage.Visibility = Visibility.Collapsed;
                    GestureTextFallbackBorder.Visibility = Visibility.Collapsed;
                    GestureVideo.Play();
                }
                else if (foundImagePath != null)
                {
                    // Display Image with explicit CacheOption.OnLoad to prevent file locking and ensure thread safety
                    var bitmap = new System.Windows.Media.Imaging.BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(foundImagePath, UriKind.Absolute);
                    bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                    bitmap.EndInit();

                    GestureVideo.Visibility = Visibility.Collapsed;
                    GestureImage.Source = bitmap;
                    GestureImage.Visibility = Visibility.Visible;
                    GestureTextFallbackBorder.Visibility = Visibility.Collapsed;
                }
                else
                {
                    // Fallback to text icon
                    GestureVideo.Visibility = Visibility.Collapsed;
                    GestureImage.Visibility = Visibility.Collapsed;
                    GestureTextFallbackBorder.Visibility = Visibility.Visible;
                    GestureMediaIcon.Text = GetVisualForSign(sign);
                }
            }
            catch (Exception ex)
            {
                // Fallback gracefully on any exception to prevent application crash
                System.Diagnostics.Debug.WriteLine($"Error loading sign asset: {ex.Message}");
                
                try
                {
                    string logText = $"Error: {ex.Message}\r\n" +
                                     $"Stack: {ex.StackTrace}\r\n" +
                                     $"BaseDir: {baseDir}\r\n" +
                                     $"RootDir: {rootDir}\r\n" +
                                     $"Sign: {sign}\r\n" +
                                     $"FoundVideo: {foundVideoPath ?? "null"}\r\n" +
                                     $"FoundImage: {foundImagePath ?? "null"}\r\n";
                    System.IO.File.WriteAllText("image_load_error.txt", logText);
                }
                catch {}

                GestureVideo.Visibility = Visibility.Collapsed;
                GestureImage.Visibility = Visibility.Collapsed;
                GestureTextFallbackBorder.Visibility = Visibility.Visible;
                GestureMediaIcon.Text = GetVisualForSign(sign);
            }
        }

        private string GetTargetSign(string title)
        {
            if (title.StartsWith("Letter "))
            {
                return title.Substring(7).ToUpper();
            }
            string target = title.ToLower().Replace("?", "").Replace(".", "").Replace("...", "").Trim();
            target = System.Text.RegularExpressions.Regex.Replace(target, @"\s+", "_");
            return target;
        }

        private string GetInstructionsForSign(string sign)
        {
            switch (sign)
            {
                // Alphabet
                case "A": return "Make a fist with your dominant hand, keeping your thumb extended upwards alongside your index finger. Keep your palm facing forward.";
                case "B": return "Extend your four fingers straight up, keeping them close together. Fold your thumb flat across your palm.";
                case "C": return "Curve your fingers and thumb to form a C-shape with your hand, as if holding a small cup. Keep your palm facing left.";
                case "D": return "Extend your index finger straight up. Touch the tips of your thumb, middle, ring, and pinky fingers together to form a circle.";
                case "E": return "Curl all your fingers and tuck them slightly inward, resting their tips on the edge of your thumb, which is folded across your palm.";
                case "F": return "Touch the tips of your index finger and thumb together to form a circle. Extend your middle, ring, and pinky fingers straight up.";
                case "G": return "Extend your index finger and thumb horizontally, parallel to each other, like a pinch gesture. Point them forward/left.";
                case "H": return "Extend your index and middle fingers straight out, together. Fold your thumb, ring, and pinky fingers into your palm.";
                case "I": return "Make a fist with your hand, but extend your pinky finger straight up. Keep your palm facing forward.";
                case "J": return "Extend your pinky finger straight up, then draw a J-shape in the air with it, curling the bottom upward.";
                case "K": return "Extend your index and middle fingers up, with the middle finger tilted slightly forward. Place your thumb tip against the middle finger.";
                case "L": return "Extend your index finger straight up and your thumb straight out horizontally to form an L-shape with your hand.";
                case "M": return "Fold your thumb across your palm, and fold your index, middle, and ring fingers over it, tucking the thumb under them.";
                case "N": return "Fold your thumb across your palm, and fold your index and middle fingers over it, tucking the thumb under them.";
                case "O": return "Curve all your fingers and thumb to touch their tips together, forming a perfect circle (O-shape).";
                case "P": return "Make the K-shape but point your hand downwards so that the extended index finger points forward and middle finger points down.";
                case "Q": return "Make the G-shape but point your hand downwards so that your index finger and thumb point towards the floor.";
                case "R": return "Extend your index and middle fingers up, crossing your middle finger behind your index finger.";
                case "S": return "Make a tight fist with your hand and place your thumb across the middle of your fingers.";
                case "T": return "Make a fist and tuck your thumb under your index finger, letting the thumb tip peek out between your index and middle fingers.";
                case "U": return "Extend your index and middle fingers straight up, holding them close together.";
                case "V": return "Extend your index and middle fingers up, separating them to form a V-shape.";
                case "W": return "Extend your index, middle, and ring fingers up, spreading them apart to form a W-shape.";
                case "X": return "Extend your index finger and bend it at the knuckles to form a hook-shape. Fold your other fingers into a fist.";
                case "Y": return "Extend your thumb and pinky finger straight out, keeping your index, middle, and ring fingers folded into your palm.";
                case "Z": return "Extend your index finger and draw a Z-shape in the air with it.";

                // Basic Words
                case "hello": return "Bring your hand to your temple (palm facing down/out) and wave outwards in a brief saluting gesture.";
                case "thank_you": return "Touch the fingertips of your dominant hand to your lips, then move your hand forward and down toward the person you are thanking (palm facing up).";
                case "please": return "Place your flat dominant hand on the center of your chest and move it in a circular motion clockwise a few times.";
                case "yes": return "Make a fist and tilt it forward and back from the wrist, mimicking a head nodding yes.";
                case "no": return "Extend your index and middle fingers together, then snap them down against your thumb quickly.";
                case "help": return "Place your closed dominant hand with thumb pointing up on top of your flat open non-dominant palm, then lift both hands up together.";
                case "good": return "Place the fingers of your flat dominant hand at your chin, then bring it down to rest on top of your open non-dominant hand.";
                case "bad": return "Place the fingers of your flat dominant hand at your chin, then swing it down and turn your palm facing down quickly with a negative expression.";
                case "love": return "Cross both arms over your chest, placing your closed hands on opposite shoulders.";
                case "friend": return "Hook your dominant index finger over your non-dominant index finger, then reverse the gesture hooking the non-dominant index over the dominant index.";

                // Intermediate
                case "how_are_you": return "Place both hands flat on your chest, roll them outwards, and point both index fingers towards the other person.";
                case "i_am_fine": return "Extend your dominant hand with fingers spread wide, touch your thumb tip to the center of your chest twice.";
                case "what_is_your_name": return "Tap the index and middle fingers of both hands together, then point to the other person and shrug your shoulders.";
                case "my_name_is": return "Point to your chest, then tap your dominant index and middle fingers vertically on top of your non-dominant fingers twice.";
                case "where_is": return "Extend your index finger and shake it side-to-side vertically while holding a questioning facial expression.";
                case "i_need_help": return "Point to your chest, then make the 'Help' sign (closed hand with thumb up resting on flat non-dominant palm).";
                case "thank_you_very_much": return "Perform the 'Thank You' sign (lips to forward motion) using both hands simultaneously for emphasis.";

                default: return "To perform this sign, review the general Filipino Sign Language manual or start gesture recognition practice to verify your posture.";
            }
        }

        private string GetVisualForSign(string sign)
        {
            if (sign.Length == 1) return sign; // Just show the letter itself (A, B, C...)
            switch (sign)
            {
                case "hello": return "👋";
                case "thank_you": return "🙏";
                case "please": return "🥺";
                case "yes": return "👍";
                case "no": return "👎";
                case "help": return "🆘";
                case "good": return "😊";
                case "bad": return "🙁";
                case "love": return "❤️";
                case "friend": return "🤝";
                case "how_are_you": return "❓";
                case "i_am_fine": return "✨";
                case "what_is_your_name": return "📛";
                case "my_name_is": return "👤";
                case "where_is": return "📍";
                case "i_need_help": return "⚠️";
                case "thank_you_very_much": return "💖";
                default: return "🤟";
            }
        }

        private void PracticeBtn_Click(object sender, RoutedEventArgs e)
        {
            GestureVideo.Stop();
            string sign = GetTargetSign(activeLessonTitle);
            OnStartLesson?.Invoke(activeModule, sign);
        }

        private void BackToLessonsBtn2_Click(object sender, RoutedEventArgs e)
        {
            GestureVideo.Stop();
            LessonDetailGrid.Visibility = Visibility.Collapsed;
            LessonsStack.Visibility = Visibility.Visible;
            BackBtn.Visibility = Visibility.Visible; // Restore back button to go back to module selection
            BackToLessonsBtnHeader.Visibility = Visibility.Collapsed;
        }

        private void BackBtn_Click(object sender, RoutedEventArgs e)
        {
            GestureVideo.Stop();
            SelectionGrid.Visibility = Visibility.Visible;
            LessonsStack.Visibility = Visibility.Collapsed;
            BackBtn.Visibility = Visibility.Collapsed;
            BackToLessonsBtnHeader.Visibility = Visibility.Collapsed;

            ModuleTitleText.Text = "Learning Modules";
            ModuleIconText.Text = "📚";
        }

        private void NextBtn_Click(object sender, RoutedEventArgs e)
        {
            if (activeLessonsList != null && activeLessonIndex >= 0)
            {
                if (activeLessonIndex < activeLessonsList.Count - 1)
                {
                    int nextIndex = activeLessonIndex + 1;
                    var nextLesson = activeLessonsList[nextIndex];
                    ShowLessonDetail(activeModule, nextLesson.Title, nextLesson.Description);
                }
                else
                {
                    // It was the last lesson and they clicked "Finish" -> Go back to lessons list
                    BackToLessonsBtn2_Click(sender, e);
                }
            }
        }

        private void PrevBtn_Click(object sender, RoutedEventArgs e)
        {
            if (activeLessonsList != null && activeLessonIndex > 0)
            {
                int prevIndex = activeLessonIndex - 1;
                var prevLesson = activeLessonsList[prevIndex];
                ShowLessonDetail(activeModule, prevLesson.Title, prevLesson.Description);
            }
        }

        private void GestureVideo_MediaEnded(object sender, RoutedEventArgs e)
        {
            GestureVideo.Position = TimeSpan.Zero;
            GestureVideo.Play();
        }
    }

    public class LessonItem
    {
        public string Title { get; set; }
        public string Description { get; set; }
    }
}
