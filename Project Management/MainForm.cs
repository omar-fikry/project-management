using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ProjectManagerUI
{

    public class InvalidTaskInputException : Exception
    {
        public InvalidTaskInputException(string message) : base(message) { }
    }

    public class ResourceConflictException : Exception
    {
        public ResourceConflictException(string message) : base(message) { }
    }

    public interface IProjectEntity
    {
        int Id { get; }
        string Name { get; }
        string GetDetails();
    }

    public abstract class Report
    {
        protected Project ProjectContext;
        protected Report(Project project) { ProjectContext = project; }
        public abstract string GenerateHeader();
        public abstract string CompileData();
        public string PrintReport() => $"{GenerateHeader()}\n{new string('=', 40)}\n{CompileData()}";
    }


    public class Project
    {
        public string Name { get; set; } = "Enterprise Project Workspace";
        public List<ProjectTask> Tasks { get; private set; } = new();
        public List<TeamMember> Members { get; private set; } = new();
        public List<Resource> Resources { get; private set; } = new();

        public int CompletedTaskCount => Tasks.Count(t => t.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase));

        public void AddTask(ProjectTask task) => Tasks.Add(task);

        public bool IsResourceReservedGlobally(int resourceId, int? excludingTaskId = null)
        {
            return Tasks.Any(t => t.Id != excludingTaskId &&
                                  t.Assignments.Any(a => a.AllocatedResource != null && a.AllocatedResource.Id == resourceId));
        }
    }

    public class ProjectTask
    {
        private static int _taskCounter = 1;
        public int Id { get; private set; }
        public string Title { get; set; }
        public int EstimatedHours { get; set; }
        public string Status { get; set; } = "Open";
        public List<Assignment> Assignments { get; private set; } = new();

        public ProjectTask(string title, int hours)
        {
            Id = _taskCounter++;
            Title = title;
            EstimatedHours = hours;
        }

        public void UpdateStatus(string status) => Status = status;
        public void AddAssignment(Assignment assignment) => Assignments.Add(assignment);

        public override string ToString() => $"[{Id}] {Title} ({Status}) — {Assignments.Count} Assigned";
    }

    public class TeamMember : IProjectEntity
    {
        public int Id { get; private set; }
        public string Name { get; private set; }
        public string Role { get; set; }

        public TeamMember(int id, string name, string role)
        {
            Id = id; Name = name; Role = role;
        }
        public string GetDetails() => $"{Name} ({Role})";
        public override string ToString() => $"{Name} ({Role})";
    }

    public class Resource : IProjectEntity
    {
        public int Id { get; private set; }
        public string Name { get; private set; }
        public string ResourceType { get; set; }

        public Resource(int id, string name, string type)
        {
            Id = id; Name = name; ResourceType = type;
        }
        public string GetDetails() => $"{Name} [{ResourceType}]";
        public override string ToString() => $"{Name} ({ResourceType})";
    }

    public class Assignment
    {
        public TeamMember AssignedStaff { get; set; }
        public Resource AllocatedResource { get; set; }
    }

    public class ExecutiveTaskReport : Report
    {
        public ExecutiveTaskReport(Project project) : base(project) { }
        public override string GenerateHeader() => $"EXECUTIVE PROJECT HEALTH SUMMARY REPORT\nProject Context: {ProjectContext.Name}";

        public override string CompileData()
        {
            string output = $"Total Tasks Active: {ProjectContext.Tasks.Count}\n\nTask Detail Breakdowns:\n";
            foreach (var t in ProjectContext.Tasks)
            {
                output += $"{t}\n";
                foreach (var assign in t.Assignments)
                {
                    output += $"  ↳ Staff Member: {assign.AssignedStaff.Name} | Paired Asset: {assign.AllocatedResource?.Name}\n";
                }
            }
            return output;
        }
    }

    // =========================================================================
    public class MainForm : Form
    {
        private Project _activeProject;

        // Metrics Layout Components
        private Panel _leftSummaryPanel;
        private Label _projectFileLabel;
        private Label _globalStatusLabel;
        private Label _currentTasksLabel;
        private Label _metricsCompletedLabel;
        private Label _directoriesHeaderLabel;
        private Label _activeStaffLabel;
        private Label _registeredAssetsLabel;

        // Core Central Control Panels
        private ListBox _taskListBox;
        private Button _addTaskBtn;
        private Button _updateStatusBtn;
        private Button _deleteTaskBtn;
        private Button _searchTaskBtn;
        private Button _viewTeamBtn;
        private Button _manageEntitiesBtn;
        private Button _generateReportBtn;

        // Dynamic Interactive Allocation Panel Controls (Added for seamless assignments)
        private ComboBox _memberSelectionCombo;
        private ComboBox _assetSelectionCombo;
        private Button _deployMatrixBtn;

        public MainForm()
        {
            _activeProject = new Project();
            InitializeUI();
            RefreshDisplayMetrics();
        }

        private void InitializeUI()
        {
            this.Text = "Project Management Workspace System";
            this.Size = new Size(1100, 660);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(245, 246, 248);
            this.Font = new Font("Segoe UI", 9.5f);

            // Left Sidebar Setup
            _leftSummaryPanel = new Panel()
            {
                Location = new Point(0, 0),
                Size = new Size(420, 660),
                BackColor = Color.FromArgb(240, 240, 240),
                Padding = new Padding(25, 30, 25, 25)
            };

            Font metricFont = new Font("Segoe UI", 11.5f, FontStyle.Regular);
            Color textDark = Color.FromArgb(30, 30, 30);

            _projectFileLabel = new Label() { Location = new Point(25, 35), AutoSize = true, Font = metricFont, ForeColor = textDark };
            _globalStatusLabel = new Label() { Text = "Global Status: Active", Location = new Point(25, 65), AutoSize = true, Font = metricFont, ForeColor = textDark };
            _currentTasksLabel = new Label() { Location = new Point(25, 95), AutoSize = true, Font = metricFont, ForeColor = textDark };
            _metricsCompletedLabel = new Label() { Location = new Point(25, 125), AutoSize = true, Font = metricFont, ForeColor = textDark };
            _directoriesHeaderLabel = new Label() { Text = "Directories Database:", Location = new Point(25, 185), AutoSize = true, Font = metricFont, ForeColor = textDark };
            _activeStaffLabel = new Label() { Location = new Point(25, 215), AutoSize = true, Font = metricFont, ForeColor = textDark };
            _registeredAssetsLabel = new Label() { Location = new Point(25, 245), AutoSize = true, Font = metricFont, ForeColor = textDark };

            _generateReportBtn = new Button()
            {
                Text = "Generate Executive Summary",
                Location = new Point(25, 535),
                Size = new Size(370, 48),
                BackColor = Color.FromArgb(46, 139, 87),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat
            };
            _generateReportBtn.FlatAppearance.BorderSize = 0;

            _leftSummaryPanel.Controls.AddRange(new Control[] {
                _projectFileLabel, _globalStatusLabel, _currentTasksLabel,
                _metricsCompletedLabel, _directoriesHeaderLabel, _activeStaffLabel,
                _registeredAssetsLabel, _generateReportBtn
            });

            // Central Control Layout
            Label workspaceTitle = new Label() { Text = "PROJECT WORKSPACE CONTROL GRID", Location = new Point(445, 25), AutoSize = true, Font = new Font("Segoe UI", 14f, FontStyle.Bold), ForeColor = Color.FromArgb(45, 55, 72) };
            _taskListBox = new ListBox() { Location = new Point(445, 75), Size = new Size(410, 330), Font = new Font("Segoe UI", 10f), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };

            // Right-hand Side Menu Buttons
            int btnX = 875;
            _addTaskBtn = CreateControlDesignButton("Add Task Entry", btnX, 75, Color.FromArgb(52, 144, 222));
            _updateStatusBtn = CreateControlDesignButton("Update Task Status", btnX, 130, Color.FromArgb(52, 144, 222));
            _deleteTaskBtn = CreateControlDesignButton("Delete Task Target", btnX, 185, Color.FromArgb(217, 83, 79));
            _searchTaskBtn = CreateControlDesignButton("Search Task Scope", btnX, 240, Color.FromArgb(108, 117, 125));
            _manageEntitiesBtn = CreateControlDesignButton("Input Team/Assets", btnX, 295, Color.FromArgb(240, 173, 78));
            _viewTeamBtn = CreateControlDesignButton("Display Directories", btnX, 350, Color.FromArgb(23, 162, 184));

            // =================================================================
            // NEW INLINE INTEGRATED DEPLOYMENT MATRIX INTERFACE
            // =================================================================
            GroupBox matrixGroup = new GroupBox()
            {
                Text = " Deployment Routing Matrix Engine ",
                Location = new Point(445, 420),
                Size = new Size(625, 175),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(111, 66, 193)
            };

            Label lblChooseMember = new Label() { Text = "Assign Registered Staff Member:", Location = new Point(20, 35), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Regular), ForeColor = Color.DimGray };
            _memberSelectionCombo = new ComboBox() { Location = new Point(20, 60), Size = new Size(270, 28), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5f) };

            Label lblChooseAsset = new Label() { Text = "Pair Single System Resource Asset:", Location = new Point(20, 100), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Regular), ForeColor = Color.DimGray };
            _assetSelectionCombo = new ComboBox() { Location = new Point(20, 125), Size = new Size(270, 28), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5f) };

            _deployMatrixBtn = new Button()
            {
                Text = "Deploy Team Matrix",
                Location = new Point(315, 60),
                Size = new Size(290, 93),
                BackColor = Color.FromArgb(111, 66, 193),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat
            };
            _deployMatrixBtn.FlatAppearance.BorderSize = 0;

            matrixGroup.Controls.AddRange(new Control[] { lblChooseMember, _memberSelectionCombo, lblChooseAsset, _assetSelectionCombo, _deployMatrixBtn });

            // Event Bindings
            _addTaskBtn.Click += AddTaskBtn_Click;
            _updateStatusBtn.Click += UpdateStatusBtn_Click;
            _deleteTaskBtn.Click += DeleteTaskBtn_Click;
            _searchTaskBtn.Click += SearchTaskBtn_Click;
            _manageEntitiesBtn.Click += ManageEntitiesBtn_Click;
            _viewTeamBtn.Click += ViewTeamBtn_Click;
            _deployMatrixBtn.Click += DeployMatrixBtn_Click;
            _generateReportBtn.Click += (s, e) => MessageBox.Show(new ExecutiveTaskReport(_activeProject).PrintReport(), "Structural Analytics Diagnosis");

            // Assembly Registration
            this.Controls.AddRange(new Control[] { _leftSummaryPanel, workspaceTitle, _taskListBox, _addTaskBtn, _updateStatusBtn, _deleteTaskBtn, _searchTaskBtn, _manageEntitiesBtn, _viewTeamBtn, matrixGroup });
        }

        private Button CreateControlDesignButton(string label, int coordinateX, int coordinateY, Color accentColor)
        {
            Button btn = new Button() { Text = label, Size = new Size(195, 42), Location = new Point(coordinateX, coordinateY), BackColor = accentColor, ForeColor = Color.White, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), FlatStyle = FlatStyle.Flat };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void RefreshDisplayMetrics()
        {
            // 1. Maintain Selection index and refresh tasks list box Frame
            int currentSelection = _taskListBox.SelectedIndex;
            _taskListBox.Items.Clear();
            foreach (var task in _activeProject.Tasks) _taskListBox.Items.Add(task);
            if (currentSelection >= 0 && currentSelection < _taskListBox.Items.Count) _taskListBox.SelectedIndex = currentSelection;

            // 2. Repopulate Dropdown Pickers dynamically to reflect changes
            _memberSelectionCombo.Items.Clear();
            foreach (var m in _activeProject.Members) _memberSelectionCombo.Items.Add(m);

            _assetSelectionCombo.Items.Clear();
            foreach (var r in _activeProject.Resources) _assetSelectionCombo.Items.Add(r);

            // 3. Update Left-Side Status Label Layout Text fields
            _projectFileLabel.Text = $"Project File: {_activeProject.Name} | Open";
            _currentTasksLabel.Text = $"Current Tasks Count: {_activeProject.Tasks.Count}";
            _metricsCompletedLabel.Text = $"Metrics Completed: {_activeProject.CompletedTaskCount}";
            _activeStaffLabel.Text = $" -> Active Staff: {_activeProject.Members.Count}";
            _registeredAssetsLabel.Text = $" -> Registered Assets: {_activeProject.Resources.Count}";
        }

        // =========================================================================
        // CORE INTEGRATED REQUIREMENT LOGIC
        // =========================================================================
        private void DeployMatrixBtn_Click(object sender, EventArgs e)
        {
            try
            {
                // Check Selection Preconditions
                if (_taskListBox.SelectedItem == null)
                {
                    MessageBox.Show("Please select a target Project Task from the upper grid view box first.", "Allocation Target Missing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                var selectedTask = (ProjectTask)_taskListBox.SelectedItem;

                if (_memberSelectionCombo.SelectedItem == null || _assetSelectionCombo.SelectedItem == null)
                {
                    MessageBox.Show("Please ensure both a Staff Member and an Asset are selected within the deployment boxes.", "Selections Incomplete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var selectedMember = (TeamMember)_memberSelectionCombo.SelectedItem;
                var selectedResource = (Resource)_assetSelectionCombo.SelectedItem;

                // RULE CHECK 1: Ensure a single member can be assigned to multiple tasks, but NOT duplicated in the same task
                if (selectedTask.Assignments.Any(a => a.AssignedStaff.Id == selectedMember.Id))
                {
                    MessageBox.Show($"{selectedMember.Name} is already assigned to this specific task structure.", "Operational Warning", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    return;
                }

                // RULE CHECK 2: "Asset should be reserved for only one task."
                if (_activeProject.IsResourceReservedGlobally(selectedResource.Id, excludingTaskId: selectedTask.Id))
                {
                    throw new ResourceConflictException($"Double-Reservation Blocked! Resource '{selectedResource.Name}' is locked onto another active task sequence.");
                }

                // Save verified configuration data mapping
                Assignment executionAssignment = new Assignment
                {
                    AssignedStaff = selectedMember,
                    AllocatedResource = selectedResource
                };

                selectedTask.AddAssignment(executionAssignment);
                RefreshDisplayMetrics();

                MessageBox.Show($"Success: Assigned {selectedMember.Name} onto '{selectedTask.Title}' utilizing reserved resource node ({selectedResource.Name}).", "Matrix Assignment Confirmed");
            }
            catch (ResourceConflictException ex)
            {
                MessageBox.Show($"Business Rules Violation: {ex.Message}", "Matrix Alignment Error", MessageBoxButtons.OK, MessageBoxIcon.Stop);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Execution runtime failure: {ex.Message}", "Error Handled");
            }
        }

        private void AddTaskBtn_Click(object sender, EventArgs e)
        {
            string title = Microsoft.VisualBasic.Interaction.InputBox("Enter Task Title Name:", "New Task");
            if (string.IsNullOrWhiteSpace(title)) return;
            string hoursRaw = Microsoft.VisualBasic.Interaction.InputBox("Input Estimated Metric Hours:", "Metrics");
            if (!int.TryParse(hoursRaw, out int hours) || hours <= 0) return;

            _activeProject.AddTask(new ProjectTask(title, hours));
            RefreshDisplayMetrics();
        }

        private void UpdateStatusBtn_Click(object sender, EventArgs e)
        {
            if (_taskListBox.SelectedItem == null) return;
            var task = (ProjectTask)_taskListBox.SelectedItem;
            string status = Microsoft.VisualBasic.Interaction.InputBox("Enter Status (Open / In-Progress / Completed):", "Update Status", task.Status);
            if (!string.IsNullOrWhiteSpace(status)) { task.UpdateStatus(status.Trim()); RefreshDisplayMetrics(); }
        }

        private void DeleteTaskBtn_Click(object sender, EventArgs e)
        {
            if (_taskListBox.SelectedItem == null) return;
            _activeProject.Tasks.Remove((ProjectTask)_taskListBox.SelectedItem);
            RefreshDisplayMetrics();
        }

        private void SearchTaskBtn_Click(object sender, EventArgs e)
        {
            string kw = Microsoft.VisualBasic.Interaction.InputBox("Query Title Keyword Range:", "Search Tasks Database");
            if (string.IsNullOrWhiteSpace(kw)) return;
            var matches = _activeProject.Tasks.Where(t => t.Title.Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();
            MessageBox.Show(matches.Count == 0 ? "No structural match indices located." : string.Join("\n", matches.Select(t => t.ToString())), "Query Results");
        }

        private void ManageEntitiesBtn_Click(object sender, EventArgs e)
        {
            string opt = Microsoft.VisualBasic.Interaction.InputBox("Type '1' to input a custom Team Member Profile\nType '2' to input a custom Resource Asset:", "Input Management Terminal Panel");
            if (opt == "1")
            {
                string name = Microsoft.VisualBasic.Interaction.InputBox("Staff Display Name:", "Input");
                string role = Microsoft.VisualBasic.Interaction.InputBox("Role Designation Specification:", "Input");
                if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(role))
                {
                    _activeProject.Members.Add(new TeamMember(_activeProject.Members.Count + 1, name.Trim(), role.Trim()));
                    RefreshDisplayMetrics();
                }
            }
            else if (opt == "2")
            {
                string name = Microsoft.VisualBasic.Interaction.InputBox("Asset Name Descriptor:", "Input");
                string type = Microsoft.VisualBasic.Interaction.InputBox("Category System Type (Hardware/Software):", "Input");
                if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(type))
                {
                    _activeProject.Resources.Add(new Resource(_activeProject.Resources.Count + 1, name.Trim(), type.Trim()));
                    RefreshDisplayMetrics();
                }
            }
        }

        private void ViewTeamBtn_Click(object sender, EventArgs e)
        {
            string output = "=== Registered Staff Directory ===\n";
            output += (_activeProject.Members.Count == 0) ? "No staff profiles registered.\n" : string.Join("\n", _activeProject.Members.Select(m => $"ID #{m.Id}: {m.Name} [{m.Role}]")) + "\n";

            output += "\n=== Asset Inventories Allocation Status ===\n";
            if (_activeProject.Resources.Count == 0) output += "No asset entities recorded.";
            foreach (var r in _activeProject.Resources)
            {
                bool isReserved = _activeProject.IsResourceReservedGlobally(r.Id);
                output += $"ID #{r.Id}: {r.Name} ({r.ResourceType}) -> {(isReserved ? "[RESERVED - LOCKED TO TASK STRUCTURE]" : "[AVAILABLE CLEAR NODE]")}\n";
            }
            MessageBox.Show(output, "System Directory Storage Log Ledger");
        }

        protected override void OnFormClosing(FormClosingEventArgs e) { base.OnFormClosing(e); Application.Exit(); }
    }
}