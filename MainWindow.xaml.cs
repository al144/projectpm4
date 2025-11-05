using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32;

namespace TanulóiNapló
{
    public partial class MainWindow : Window
    {
        private List<Student> students;
        private Student currentStudent;

        public MainWindow()
        {
            InitializeComponent();
            InitializeData();
            LoadStudentComboBox();
        }

        private void InitializeData()
        {
            students = new List<Student>
            {
                new Student
                {
                    Name = "Kovács Anna",
                    Subjects = new ObservableCollection<Subject>
                    {
                        new Subject { SubjectName = "Matematika" },
                        new Subject { SubjectName = "Magyar irodalom" },
                        new Subject { SubjectName = "Történelem" },
                        new Subject { SubjectName = "Angol nyelv" },
                        new Subject { SubjectName = "Fizika" }
                    }
                },
                new Student
                {
                    Name = "Nagy Péter",
                    Subjects = new ObservableCollection<Subject>
                    {
                        new Subject { SubjectName = "Matematika" },
                        new Subject { SubjectName = "Magyar irodalom" },
                        new Subject { SubjectName = "Informatika" },
                        new Subject { SubjectName = "Angol nyelv" },
                        new Subject { SubjectName = "Biológia" }
                    }
                },
                new Student
                {
                    Name = "Szabó Eszter",
                    Subjects = new ObservableCollection<Subject>
                    {
                        new Subject { SubjectName = "Matematika" },
                        new Subject { SubjectName = "Magyar irodalom" },
                        new Subject { SubjectName = "Kémia" },
                        new Subject { SubjectName = "Német nyelv" },
                        new Subject { SubjectName = "Földrajz" }
                    }
                },
                new Student
                {
                    Name = "Tóth Balázs",
                    Subjects = new ObservableCollection<Subject>
                    {
                        new Subject { SubjectName = "Matematika" },
                        new Subject { SubjectName = "Magyar irodalom" },
                        new Subject { SubjectName = "Informatika" },
                        new Subject { SubjectName = "Fizika" },
                        new Subject { SubjectName = "Testnevelés" }
                    }
                }
            };
        }

        private void LoadStudentComboBox()
        {
            StudentComboBox.ItemsSource = students.Select(s => s.Name).ToList();
            if (StudentComboBox.Items.Count > 0)
                StudentComboBox.SelectedIndex = 0;
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            if (StudentComboBox.SelectedItem != null)
            {
                string selectedName = StudentComboBox.SelectedItem.ToString();
                currentStudent = students.FirstOrDefault(s => s.Name == selectedName);

                if (currentStudent != null)
                {
                    LoginPanel.Visibility = Visibility.Collapsed;
                    MainPanel.Visibility = Visibility.Visible;
                    WelcomeText.Text = $"Üdvözöl a Tanulói Napló, {currentStudent.Name}!";
                    LoadStudentData();
                }
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            MainPanel.Visibility = Visibility.Collapsed;
            AdminPanel.Visibility = Visibility.Collapsed;
            LoginPanel.Visibility = Visibility.Visible;
            currentStudent = null;
        }

        private void LoadStudentData()
        {
            SubjectsItemsControl.ItemsSource = null;
            SubjectsItemsControl.ItemsSource = currentStudent.Subjects;
            UpdateSummary();
        }

        private void AddGradeButton_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn == null) return;

            string subjectName = btn.Tag.ToString();
            Subject subject = currentStudent.Subjects.FirstOrDefault(s => s.SubjectName == subjectName);
            if (subject == null) return;

            // Megkeressük a szülő Border-t, majd azon belül a TextBox-okat és ComboBox-ot
            DependencyObject parent = btn;
            while (parent != null && !(parent is Border))
            {
                parent = VisualTreeHelper.GetParent(parent);
            }

            if (parent == null) return;

            ComboBox gradeCombo = FindVisualChild<ComboBox>(parent, "GradeValueCombo");
            TextBox topicBox = FindVisualChild<TextBox>(parent, "GradeTopicTextBox");
            TextBox typeBox = FindVisualChild<TextBox>(parent, "GradeTypeTextBox");

            if (gradeCombo == null || topicBox == null || typeBox == null) return;

            ComboBoxItem selectedItem = gradeCombo.SelectedItem as ComboBoxItem;
            if (selectedItem == null) return;

            int gradeValue = int.Parse(selectedItem.Content.ToString());
            string topic = topicBox.Text;
            string type = typeBox.Text;

            if (string.IsNullOrWhiteSpace(topic) || string.IsNullOrWhiteSpace(type))
            {
                MessageBox.Show("Kérlek add meg a témát és a típust!", "Figyelmeztetés", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Grade newGrade = new Grade
            {
                Value = gradeValue,
                Topic = topic,
                Type = type,
                Date = DateTime.Now
            };

            subject.Grades.Add(newGrade);

            // Reset input fields
            topicBox.Text = "Téma";
            typeBox.Text = "Típus";
            gradeCombo.SelectedIndex = 4; // 5-ös jegy

            LoadStudentData();
        }

        private T FindVisualChild<T>(DependencyObject parent, string name) where T : FrameworkElement
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);

                if (child is T element && (string.IsNullOrEmpty(name) || element.Name == name))
                {
                    return element;
                }

                T result = FindVisualChild<T>(child, name);
                if (result != null)
                    return result;
            }
            return null;
        }

        private void UpdateSummary()
        {
            double overallAvg = currentStudent.GetOverallAverage();
            OverallAverageText.Text = $"Összesített átlag: {overallAvg:F2}";

            int failingCount = currentStudent.Subjects.Count(s => s.Average < 1.75);
            DropoutCheckBox.IsChecked = failingCount >= 3;
        }

        private void AdminButton_Click(object sender, RoutedEventArgs e)
        {
            MainPanel.Visibility = Visibility.Collapsed;
            AdminPanel.Visibility = Visibility.Visible;
            LoadAdminData();
        }

        private void BackFromAdminButton_Click(object sender, RoutedEventArgs e)
        {
            AdminPanel.Visibility = Visibility.Collapsed;
            MainPanel.Visibility = Visibility.Visible;
        }

        private void LoadAdminData()
        {
            // Tantárgyak átlagai - minden tantárgy külön
            var allSubjects = students
                .SelectMany(s => s.Subjects)
                .GroupBy(s => s.SubjectName)
                .Select(g => new
                {
                    SubjectName = g.Key,
                    OverallAverage = g.Average(s => s.Average)
                })
                .OrderBy(x => x.SubjectName)
                .ToList();

            SubjectsDataGrid.ItemsSource = allSubjects;

            // Tanulók átlagai
            var studentSummaries = students.Select(s => new
            {
                Name = s.Name,
                OverallAverage = s.GetOverallAverage(),
                IsFailing = s.Subjects.Count(sub => sub.Average < 1.75) >= 3
            }).OrderBy(x => x.Name).ToList();

            StudentsDataGrid.ItemsSource = studentSummaries;
        }

        private void SaveToCsvButton_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Filter = "CSV fájl (*.csv)|*.csv",
                FileName = $"tanuloi_naplo_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            };

            if (saveDialog.ShowDialog() == true)
            {
                try
                {
                    StringBuilder csv = new StringBuilder();

                    // Fejléc
                    csv.AppendLine("Tanuló;Tantárgy;Jegy;Téma;Típus;Dátum;Tantárgy átlag;Összesített átlag;Bukásra áll");

                    // Adatok
                    foreach (var student in students)
                    {
                        double overallAvg = student.GetOverallAverage();
                        bool isFailing = student.Subjects.Count(s => s.Average < 1.75) >= 3;

                        foreach (var subject in student.Subjects)
                        {
                            if (subject.Grades.Count > 0)
                            {
                                foreach (var grade in subject.Grades)
                                {
                                    csv.AppendLine($"{student.Name};{subject.SubjectName};{grade.Value};{grade.Topic};{grade.Type};{grade.Date:yyyy-MM-dd HH:mm};{subject.Average:F2};{overallAvg:F2};{(isFailing ? "Igen" : "Nem")}");
                                }
                            }
                            else
                            {
                                // Ha nincs jegy, akkor is szerepeljen a tantárgy
                                csv.AppendLine($"{student.Name};{subject.SubjectName};;;;;{subject.Average:F2};{overallAvg:F2};{(isFailing ? "Igen" : "Nem")}");
                            }
                        }
                    }

                    File.WriteAllText(saveDialog.FileName, csv.ToString(), Encoding.UTF8);
                    MessageBox.Show("Az adatok sikeresen mentve CSV formátumban!", "Mentés sikeres", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hiba történt a mentés során: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void SaveToJsonButton_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Filter = "JSON fájl (*.json)|*.json",
                FileName = $"tanuloi_naplo_{DateTime.Now:yyyyMMdd_HHmmss}.json"
            };

            if (saveDialog.ShowDialog() == true)
            {
                try
                {
                    var options = new JsonSerializerOptions
                    {
                        WriteIndented = true,
                        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                    };

                    string json = JsonSerializer.Serialize(students, options);
                    File.WriteAllText(saveDialog.FileName, json, Encoding.UTF8);
                    MessageBox.Show("Az adatok sikeresen mentve JSON formátumban!", "Mentés sikeres", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hiba történt a mentés során: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }

    public class Student
    {
        public string Name { get; set; }
        public ObservableCollection<Subject> Subjects { get; set; }

        public double GetOverallAverage()
        {
            if (Subjects == null || Subjects.Count == 0)
                return 0;

            var subjectsWithGrades = Subjects.Where(s => s.Grades.Count > 0).ToList();
            if (subjectsWithGrades.Count == 0)
                return 0;

            return subjectsWithGrades.Average(s => s.Average);
        }
    }

    public class Subject
    {
        public string SubjectName { get; set; }
        public ObservableCollection<Grade> Grades { get; set; }

        public Subject()
        {
            Grades = new ObservableCollection<Grade>();
        }

        public double Average
        {
            get
            {
                if (Grades == null || Grades.Count == 0)
                    return 0;
                return Grades.Average(g => g.Value);
            }
        }

        public Brush AverageBrush
        {
            get
            {
                return Average < 2.0 ? Brushes.Red : Brushes.Green;
            }
        }
    }

    public class Grade
    {
        public int Value { get; set; }
        public string Topic { get; set; }
        public string Type { get; set; }
        public DateTime Date { get; set; }

        public string Tooltip
        {
            get
            {
                return $"Téma: {Topic}\nTípus: {Type}\nDátum: {Date:yyyy.MM.dd HH:mm}";
            }
        }
    }
}