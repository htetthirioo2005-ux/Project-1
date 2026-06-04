using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Microsoft.Data.Sqlite;

namespace Gr8FoodAdminMac;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        Database.Initialize();
        AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace().StartWithClassicDesktopLifetime(args);
    }
}

public class App : Application
{
    public override void Initialize()
    {
        Styles.Add(new Avalonia.Themes.Fluent.FluentTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}

public class MainWindow : Window
{
    private readonly AdminRepository repository = new();
    private User? currentUser;
    private string currentPage = "Dashboard";
    private Border contentHost = new();
    private bool filtersReady;

    private readonly TextBox loginIdBox = new();
    private readonly TextBox loginPasswordBox = new() { PasswordChar = '*' };
    private readonly TextBlock loginMessage = new();

    private readonly TextBox userIdBox = new();
    private readonly TextBox userLoginBox = new();
    private readonly TextBox userPasswordBox = new() { PasswordChar = '*' };
    private readonly TextBox userNameBox = new();
    private readonly TextBox userPhoneBox = new();
    private readonly ComboBox userRoleBox = new();
    private readonly TextBox userWalletBox = new();
    private readonly CheckBox userActiveBox = new() { Content = "Active", IsChecked = true };

    private readonly ComboBox reportMonthBox = new();
    private readonly ComboBox reportYearBox = new();
    private readonly ComboBox reportCategoryBox = new();
    private readonly ComboBox reportChefBox = new();

    private readonly TextBox ownNameBox = new();
    private readonly TextBox ownEmailBox = new();
    private readonly TextBox ownPhoneBox = new();
    private readonly TextBox ownPasswordBox = new() { PasswordChar = '*' };

    private static readonly IBrush BackgroundBrush = MakeBrush("#0f1017");
    private static readonly IBrush SidebarBrush = MakeBrush("#191b28");
    private static readonly IBrush CardBrush = MakeBrush("#22263a");
    private static readonly IBrush FieldBrush = MakeBrush("#151620");
    private static readonly IBrush MutedBrush = MakeBrush("#9aa3b8");
    private static readonly IBrush BorderLineBrush = MakeBrush("#30354e");
    private static readonly IBrush AccentBrush = MakeBrush("#9b5cff");
    private static readonly IBrush OrangeBrush = MakeBrush("#ff642d");
    private static readonly IBrush GreenBrush = MakeBrush("#35c773");
    private static readonly IBrush DangerBrush = MakeBrush("#ff6b7a");

    public MainWindow()
    {
        Title = "Gr8Food - System Admin Interface";
        Width = 1280;
        Height = 720;
        Background = BackgroundBrush;
        Content = BuildLoginView();
    }

    private Control BuildLoginView()
    {
        Grid root = new() { Background = BackgroundBrush };
        Border card = new()
        {
            Width = 340,
            Height = 510,
            Background = MakeBrush("#1d1e2d"),
            BorderBrush = BorderLineBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(28),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        StackPanel panel = new() { Spacing = 14 };
        panel.Children.Add(new TextBlock
        {
            Text = "Gr8Food",
            FontSize = 34,
            FontWeight = FontWeight.Bold,
            Foreground = OrangeBrush,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, -8)
        });
        panel.Children.Add(new TextBlock
        {
            Text = "Management System",
            FontSize = 15,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 28)
        });
        panel.Children.Add(new TextBlock
        {
            Text = "Sign In",
            FontSize = 26,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White
        });

        panel.Children.Add(FieldLabel("LOGIN ID"));
        StyleTextBox(loginIdBox, "Enter your login ID");
        panel.Children.Add(loginIdBox);
        panel.Children.Add(FieldLabel("PASSWORD"));
        StyleTextBox(loginPasswordBox, "Enter your password");
        panel.Children.Add(loginPasswordBox);

        Button signIn = PrimaryButton("Sign In", 112);
        signIn.Click += (_, _) => Login();
        panel.Children.Add(signIn);

        loginMessage.Foreground = DangerBrush;
        panel.Children.Add(loginMessage);

        card.Child = panel;
        root.Children.Add(card);
        return root;
    }

    private void Login()
    {
        loginMessage.Text = "";

        if (string.IsNullOrWhiteSpace(loginIdBox.Text) || string.IsNullOrWhiteSpace(loginPasswordBox.Text))
        {
            loginMessage.Text = "Enter login ID and password.";
            return;
        }

        User? user = repository.Login(loginIdBox.Text.Trim(), PasswordService.Hash(loginPasswordBox.Text));
        if (user == null)
        {
            loginMessage.Text = "Invalid login details.";
            return;
        }

        if (user.Role != "System Admin")
        {
            loginMessage.Text = "Only System Admin users can use this module.";
            return;
        }

        currentUser = user;
        ShowPage("Dashboard");
    }

    private void ShowPage(string page)
    {
        currentPage = page;
        Content = BuildShell();
        contentHost.Child = page switch
        {
            "Manage Users" => BuildUsersPage(),
            "Sales Report" => BuildReportPage(),
            "My Profile" => BuildProfilePage(),
            _ => BuildDashboardPage()
        };
    }

    private Control BuildShell()
    {
        Grid shell = new()
        {
            Background = BackgroundBrush,
            ColumnDefinitions = new ColumnDefinitions("230,*")
        };

        shell.Children.Add(BuildSidebar());
        contentHost = new Border
        {
            Background = BackgroundBrush,
            Padding = new Thickness(28, 24)
        };
        Grid.SetColumn(contentHost, 1);
        shell.Children.Add(contentHost);
        return shell;
    }

    private Control BuildSidebar()
    {
        Border sidebar = new()
        {
            Background = SidebarBrush,
            BorderBrush = BorderLineBrush,
            BorderThickness = new Thickness(0, 0, 1, 0)
        };

        Grid layout = new()
        {
            RowDefinitions = new RowDefinitions("Auto,*,Auto")
        };

        StackPanel brand = new() { Spacing = 8, Margin = new Thickness(20, 30, 20, 20) };
        brand.Children.Add(new TextBlock
        {
            Text = "Gr8Food",
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            Foreground = OrangeBrush
        });
        brand.Children.Add(Pill("System Admin", AccentBrush));
        layout.Children.Add(brand);

        StackPanel nav = new() { Spacing = 10, Margin = new Thickness(12, 20) };
        nav.Children.Add(NavButton("Dashboard"));
        nav.Children.Add(NavButton("Manage Users"));
        nav.Children.Add(NavButton("Sales Report"));
        nav.Children.Add(NavButton("My Profile"));
        Grid.SetRow(nav, 1);
        layout.Children.Add(nav);

        StackPanel bottom = new() { Margin = new Thickness(20), Spacing = 8 };
        bottom.Children.Add(new TextBlock
        {
            Text = "admin_01",
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold
        });
        bottom.Children.Add(new TextBlock
        {
            Text = "System Admin",
            Foreground = MutedBrush,
            FontSize = 12
        });
        Button logout = SmallButton("<- Logout");
        logout.Click += (_, _) =>
        {
            currentUser = null;
            loginPasswordBox.Text = "";
            Content = BuildLoginView();
        };
        bottom.Children.Add(logout);
        Grid.SetRow(bottom, 2);
        layout.Children.Add(bottom);

        sidebar.Child = layout;
        return sidebar;
    }

    private Button NavButton(string page)
    {
        bool active = currentPage == page;
        string icon = page == "Dashboard" ? "HOME" : page == "Manage Users" ? "USERS" : page == "Sales Report" ? "REPORT" : "PROFILE";
        Button button = new()
        {
            Content = $"{icon}  {page}",
            Height = 44,
            Padding = new Thickness(16, 0),
            Background = active ? MakeBrush("#32234b") : Brushes.Transparent,
            Foreground = active ? AccentBrush : MutedBrush,
            BorderBrush = Brushes.Transparent,
            FontWeight = active ? FontWeight.Bold : FontWeight.Normal,
            HorizontalContentAlignment = HorizontalAlignment.Left
        };
        button.Click += (_, _) => ShowPage(page);
        return button;
    }

    private Control BuildDashboardPage()
    {
        List<User> users = repository.GetUsers();
        List<SalesReportRow> monthRows = repository.GetSalesReport(DateTime.Now.Month, DateTime.Now.Year, null, null);

        StackPanel page = new() { Spacing = 24 };
        page.Children.Add(PageHeader("Dashboard Overview", "Welcome back, Admin."));

        Grid cards = new() { ColumnDefinitions = new ColumnDefinitions("*,*,*,*") };
        AddMetricCard(cards, 0, "Users", users.Count.ToString(), "Total Users");
        AddMetricCard(cards, 1, "Orders", repository.CountOrders().ToString(), "Total Orders");
        AddMetricCard(cards, 2, "RM", $"RM {monthRows.Sum(row => row.LineTotal):0}", "Monthly Revenue");
        AddMetricCard(cards, 3, "Menu", repository.CountMenuItems().ToString(), "Menu Items");
        page.Children.Add(cards);

        Border activity = Card(new Thickness(20));
        StackPanel panel = new() { Spacing = 18 };
        panel.Children.Add(TitleText("Recent Activity", 18));
        panel.Children.Add(ActivityRow("10:32 AM", "New user registered - priya@email.com", MakeBrush("#345dc8")));
        panel.Children.Add(ActivityRow("09:14 AM", $"Sales report generated for {DateTime.Now:MMMM yyyy}", GreenBrush));
        panel.Children.Add(ActivityRow("Yesterday", "Chef Ali updated 3 menu items", MakeBrush("#345dc8")));
        activity.Child = panel;
        page.Children.Add(activity);

        return page;
    }

    private Control BuildUsersPage()
    {
        List<User> users = repository.GetUsers();
        StackPanel page = new() { Spacing = 22 };

        Grid header = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        header.Children.Add(PageHeader("Manage Users", "Add, remove or update user profiles"));
        Button add = PrimaryButton("+ Add User", 120);
        add.Click += (_, _) =>
        {
            ClearUserForm();
            ShowUserEditor(true);
        };
        Grid.SetColumn(add, 1);
        header.Children.Add(add);
        page.Children.Add(header);

        Border table = Card(new Thickness(0));
        Grid grid = new()
        {
            RowDefinitions = BuildRows(users.Count + 1),
            ColumnDefinitions = new ColumnDefinitions("110,*,180,*,170,210")
        };

        AddCell(grid, 0, 0, "ID", true, MutedBrush);
        AddCell(grid, 0, 1, "NAME", true, MutedBrush);
        AddCell(grid, 0, 2, "ROLE", true, MutedBrush);
        AddCell(grid, 0, 3, "EMAIL", true, MutedBrush);
        AddCell(grid, 0, 4, "STATUS", true, MutedBrush);
        AddCell(grid, 0, 5, "ACTIONS", true, MutedBrush);

        for (int i = 0; i < users.Count; i++)
        {
            User user = users[i];
            int row = i + 1;
            AddCell(grid, row, 0, $"U{user.UserId:000}", false, AccentBrush);
            AddCell(grid, row, 1, user.FullName, false, Brushes.White);
            AddControlCell(grid, row, 2, Pill(user.Role, RoleBrush(user.Role)));
            AddCell(grid, row, 3, user.LoginId, false, MutedBrush);
            AddControlCell(grid, row, 4, Pill(user.IsActive ? "Active" : "Suspended", user.IsActive ? GreenBrush : DangerBrush));

            StackPanel actions = new() { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
            Button edit = SmallButton("Edit");
            edit.Click += (_, _) =>
            {
                FillUserForm(user);
                ShowUserEditor(false);
            };
            Button remove = DangerButton("Remove");
            remove.Click += (_, _) =>
            {
                if (currentUser != null && user.UserId == currentUser.UserId)
                {
                    ShowMessage("You cannot remove your own account.");
                    return;
                }

                repository.RemoveUser(user.UserId);
                ShowPage("Manage Users");
            };
            actions.Children.Add(edit);
            actions.Children.Add(remove);
            AddControlCell(grid, row, 5, actions);
        }

        table.Child = grid;
        page.Children.Add(table);
        return page;
    }

    private Control BuildReportPage()
    {
        EnsureReportFilters();
        List<SalesReportRow> rows = ReadReportRows();

        StackPanel page = new() { Spacing = 22 };
        page.Children.Add(PageHeader("Sales Report", "Filter by month/year, category or chef"));

        StackPanel filters = new() { Orientation = Orientation.Horizontal, Spacing = 10 };
        StyleComboBox(reportMonthBox, 150);
        StyleComboBox(reportYearBox, 125);
        StyleComboBox(reportCategoryBox, 150);
        StyleComboBox(reportChefBox, 150);
        filters.Children.Add(reportMonthBox);
        filters.Children.Add(reportYearBox);
        filters.Children.Add(reportCategoryBox);
        filters.Children.Add(reportChefBox);
        Button apply = PrimaryButton("Apply Filter", 120);
        apply.Click += (_, _) => ShowPage("Sales Report");
        filters.Children.Add(apply);
        page.Children.Add(filters);

        Grid cards = new() { ColumnDefinitions = new ColumnDefinitions("*,*,*") };
        AddMetricCard(cards, 0, "Orders", rows.Count.ToString(), "Total Orders");
        AddMetricCard(cards, 1, "RM", $"RM {rows.Sum(row => row.LineTotal):0}", "Total Revenue");
        string topCategory = rows.GroupBy(row => row.CategoryName).OrderByDescending(group => group.Sum(row => row.LineTotal)).FirstOrDefault()?.Key ?? "-";
        AddMetricCard(cards, 2, "Top", topCategory, "Top Category");
        page.Children.Add(cards);

        var grouped = rows
            .GroupBy(row => new { Month = DateTime.Parse(row.OrderDate).ToString("MMM yyyy"), row.CategoryName, row.ChefName })
            .Select(group => new
            {
                group.Key.Month,
                group.Key.CategoryName,
                group.Key.ChefName,
                Orders = group.Select(row => row.OrderId).Distinct().Count(),
                Revenue = group.Sum(row => row.LineTotal)
            })
            .ToList();

        Border table = Card(new Thickness(0));
        Grid grid = new()
        {
            RowDefinitions = BuildRows(grouped.Count + 1),
            ColumnDefinitions = new ColumnDefinitions("180,*,*,160,180")
        };
        AddCell(grid, 0, 0, "MONTH", true, MutedBrush);
        AddCell(grid, 0, 1, "CATEGORY", true, MutedBrush);
        AddCell(grid, 0, 2, "CHEF", true, MutedBrush);
        AddCell(grid, 0, 3, "ORDERS", true, MutedBrush);
        AddCell(grid, 0, 4, "REVENUE", true, MutedBrush);

        for (int i = 0; i < grouped.Count; i++)
        {
            int row = i + 1;
            AddCell(grid, row, 0, grouped[i].Month, false, MutedBrush);
            AddControlCell(grid, row, 1, Pill(grouped[i].CategoryName, MakeBrush("#e47745")));
            AddCell(grid, row, 2, grouped[i].ChefName, false, Brushes.White);
            AddCell(grid, row, 3, grouped[i].Orders.ToString(), false, MutedBrush);
            AddCell(grid, row, 4, $"RM{grouped[i].Revenue:0.00}", false, GreenBrush);
        }

        table.Child = grid;
        page.Children.Add(table);
        return page;
    }

    private Control BuildProfilePage()
    {
        if (currentUser != null)
        {
            ownNameBox.Text = currentUser.FullName;
            ownEmailBox.Text = currentUser.LoginId;
            ownPhoneBox.Text = currentUser.Phone;
            ownPasswordBox.Text = "";
        }

        StackPanel page = new() { Spacing = 24 };
        page.Children.Add(PageHeader("My Profile", "Update your personal information"));

        Border card = Card(new Thickness(26));
        card.Width = 560;
        card.HorizontalAlignment = HorizontalAlignment.Left;
        StackPanel form = new() { Spacing = 14 };

        StackPanel identity = new() { Orientation = Orientation.Horizontal, Spacing = 18 };
        identity.Children.Add(new Border
        {
            Width = 76,
            Height = 76,
            CornerRadius = new CornerRadius(40),
            Background = MakeBrush("#3c2367"),
            Child = new TextBlock
            {
                Text = "Admin",
                Foreground = AccentBrush,
                FontSize = 14,
                FontWeight = FontWeight.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        });
        StackPanel identityText = new() { VerticalAlignment = VerticalAlignment.Center, Spacing = 6 };
        identityText.Children.Add(TitleText(currentUser?.FullName ?? "Admin User", 20));
        identityText.Children.Add(Pill("System Admin", AccentBrush));
        identity.Children.Add(identityText);
        form.Children.Add(identity);
        form.Children.Add(new Border { Height = 1, Background = BorderLineBrush, Margin = new Thickness(0, 12) });

        AddProfileField(form, "FULL NAME", ownNameBox, "Admin User");
        AddProfileField(form, "EMAIL ADDRESS", ownEmailBox, "admin@gr8food.com");
        AddProfileField(form, "PHONE NUMBER", ownPhoneBox, "+60 12-345 6789");
        AddProfileField(form, "NEW PASSWORD", ownPasswordBox, "Leave blank to keep current");

        Button save = PrimaryButton("Save Changes", 150);
        save.Click += (_, _) => SaveProfile();
        form.Children.Add(save);
        card.Child = form;
        page.Children.Add(card);
        return page;
    }

    private void ShowUserEditor(bool isNewUser)
    {
        Window editor = new()
        {
            Title = isNewUser ? "Add User" : "Edit User",
            Width = 440,
            Height = 560,
            Background = BackgroundBrush,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        Border card = Card(new Thickness(24));
        StackPanel form = new() { Spacing = 10 };
        form.Children.Add(TitleText(isNewUser ? "Add User" : "Edit User", 22));
        AddProfileField(form, "LOGIN ID / EMAIL", userLoginBox, "user@email.com");
        AddProfileField(form, "PASSWORD", userPasswordBox, isNewUser ? "Required" : "Leave blank to keep current");
        AddProfileField(form, "FULL NAME", userNameBox, "Full name");
        AddProfileField(form, "PHONE", userPhoneBox, "Phone number");
        userRoleBox.ItemsSource = new[] { "System Admin", "Manager", "Chef", "Customer" };
        AddProfileField(form, "ROLE", userRoleBox, "Select role");
        AddProfileField(form, "WALLET BALANCE", userWalletBox, "0.00");
        userActiveBox.Foreground = Brushes.White;
        form.Children.Add(userActiveBox);

        StackPanel buttons = new() { Orientation = Orientation.Horizontal, Spacing = 10 };
        Button save = PrimaryButton(isNewUser ? "Add User" : "Save User", 130);
        save.Click += (_, _) =>
        {
            if (isNewUser)
            {
                AddUser();
            }
            else
            {
                UpdateUser();
            }

            editor.Close();
            ShowPage("Manage Users");
        };
        Button cancel = SmallButton("Cancel");
        cancel.Click += (_, _) => editor.Close();
        buttons.Children.Add(save);
        buttons.Children.Add(cancel);
        form.Children.Add(buttons);

        card.Child = form;
        editor.Content = card;
        editor.ShowDialog(this);
    }

    private void FillUserForm(User user)
    {
        userIdBox.Text = user.UserId.ToString();
        userLoginBox.Text = user.LoginId;
        userPasswordBox.Text = "";
        userNameBox.Text = user.FullName;
        userPhoneBox.Text = user.Phone;
        userRoleBox.SelectedItem = user.Role;
        userWalletBox.Text = user.WalletBalance.ToString("0.00");
        userActiveBox.IsChecked = user.IsActive;
    }

    private List<SalesReportRow> ReadReportRows()
    {
        int? month = reportMonthBox.SelectedIndex <= 0 ? null : int.Parse(reportMonthBox.SelectedItem?.ToString()?.Split(' ')[0] ?? "0");
        int? year = reportYearBox.SelectedIndex <= 0 ? null : int.Parse(reportYearBox.SelectedItem?.ToString() ?? "0");
        string? category = reportCategoryBox.SelectedIndex <= 0 ? null : reportCategoryBox.SelectedItem?.ToString();
        string? chef = reportChefBox.SelectedIndex <= 0 ? null : reportChefBox.SelectedItem?.ToString();
        return repository.GetSalesReport(month, year, category, chef);
    }

    private void EnsureReportFilters()
    {
        if (filtersReady)
        {
            return;
        }

        reportMonthBox.ItemsSource = new[] { "All Month/Years", "1 Jan", "2 Feb", "3 Mar", "4 Apr", "5 May", "6 Jun", "7 Jul", "8 Aug", "9 Sep", "10 Oct", "11 Nov", "12 Dec" };
        reportMonthBox.SelectedIndex = 0;
        int year = DateTime.Now.Year;
        reportYearBox.ItemsSource = new[] { "All Years", (year - 1).ToString(), year.ToString(), (year + 1).ToString() };
        reportYearBox.SelectedIndex = 0;
        reportCategoryBox.ItemsSource = new[] { "All Categories" }.Concat(repository.GetCategories()).ToList();
        reportCategoryBox.SelectedIndex = 0;
        reportChefBox.ItemsSource = new[] { "All Chefs" }.Concat(repository.GetChefs()).ToList();
        reportChefBox.SelectedIndex = 0;
        filtersReady = true;
    }

    private Control PageHeader(string title, string subtitle)
    {
        StackPanel header = new() { Spacing = 2 };
        header.Children.Add(TitleText(title, 26));
        header.Children.Add(new TextBlock { Text = subtitle, Foreground = MutedBrush, FontSize = 16 });
        return header;
    }

    private TextBlock TitleText(string text, double size)
    {
        return new TextBlock
        {
            Text = text,
            Foreground = Brushes.White,
            FontSize = size,
            FontWeight = FontWeight.Bold
        };
    }

    private void AddMetricCard(Grid grid, int column, string icon, string value, string label)
    {
        Border card = Card(new Thickness(18));
        card.Margin = new Thickness(column == 0 ? 0 : 8, 0, column == 3 ? 0 : 8, 0);
        StackPanel row = new() { Orientation = Orientation.Horizontal, Spacing = 16 };
        row.Children.Add(new Border
        {
            Width = 48,
            Height = 48,
            CornerRadius = new CornerRadius(10),
            Background = MakeBrush("#32234b"),
            Child = new TextBlock
            {
                Text = icon,
                Foreground = AccentBrush,
                FontSize = 14,
                FontWeight = FontWeight.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        });
        StackPanel text = new() { VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(new TextBlock { Text = value, Foreground = Brushes.White, FontSize = 22, FontWeight = FontWeight.Bold });
        text.Children.Add(new TextBlock { Text = label, Foreground = MutedBrush, FontSize = 13 });
        row.Children.Add(text);
        card.Child = row;
        Grid.SetColumn(card, column);
        grid.Children.Add(card);
    }

    private Control ActivityRow(string time, string text, IBrush badgeBrush)
    {
        StackPanel row = new() { Orientation = Orientation.Horizontal, Spacing = 12 };
        row.Children.Add(Pill(time, badgeBrush));
        row.Children.Add(new TextBlock { Text = text, Foreground = MutedBrush, VerticalAlignment = VerticalAlignment.Center });
        return row;
    }

    private RowDefinitions BuildRows(int count)
    {
        RowDefinitions rows = new();
        for (int i = 0; i < count; i++)
        {
            rows.Add(new RowDefinition(i == 0 ? new GridLength(42) : new GridLength(46)));
        }

        return rows;
    }

    private void AddCell(Grid grid, int row, int column, string text, bool heading, IBrush foreground)
    {
        TextBlock block = new()
        {
            Text = text,
            Foreground = foreground,
            FontWeight = heading ? FontWeight.Bold : FontWeight.Normal,
            FontSize = heading ? 12 : 14,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(16, 0)
        };
        AddControlCell(grid, row, column, block);
    }

    private void AddControlCell(Grid grid, int row, int column, Control control)
    {
        Grid.SetRow(control, row);
        Grid.SetColumn(control, column);
        grid.Children.Add(control);
    }

    private Border Card(Thickness padding)
    {
        return new Border
        {
            Background = CardBrush,
            BorderBrush = BorderLineBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = padding
        };
    }

    private Control Pill(string text, IBrush color)
    {
        return new Border
        {
            Background = MakeBrush("#2d2440"),
            BorderBrush = color,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 3),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = text,
                Foreground = color,
                FontSize = 12,
                FontWeight = FontWeight.Bold
            }
        };
    }

    private TextBlock FieldLabel(string text)
    {
        return new TextBlock { Text = text, Foreground = Brushes.White, FontWeight = FontWeight.Bold, FontSize = 13 };
    }

    private Button PrimaryButton(string text, double width)
    {
        return new Button
        {
            Content = text,
            Width = width,
            Height = 38,
            Background = Brushes.White,
            Foreground = MakeBrush("#151620"),
            BorderBrush = Brushes.Transparent,
            FontWeight = FontWeight.Bold
        };
    }

    private Button SmallButton(string text)
    {
        return new Button
        {
            Content = text,
            Width = 82,
            Height = 28,
            Background = Brushes.White,
            Foreground = MutedBrush,
            BorderBrush = Brushes.Transparent
        };
    }

    private Button DangerButton(string text)
    {
        Button button = SmallButton(text);
        button.Foreground = DangerBrush;
        return button;
    }

    private void StyleTextBox(TextBox box, string watermark)
    {
        box.Watermark = watermark;
        box.Height = 34;
        box.Background = FieldBrush;
        box.Foreground = Brushes.White;
        box.BorderBrush = BorderLineBrush;
    }

    private void StyleComboBox(ComboBox box, double width)
    {
        box.Width = width;
        box.Height = 38;
        box.Background = CardBrush;
        box.Foreground = MutedBrush;
        box.BorderBrush = BorderLineBrush;
    }

    private void AddProfileField(StackPanel panel, string label, Control control, string watermark)
    {
        panel.Children.Add(new TextBlock { Text = label, Foreground = MutedBrush, FontSize = 12, FontWeight = FontWeight.Bold });

        if (control is TextBox textBox)
        {
            StyleTextBox(textBox, watermark);
        }
        else if (control is ComboBox comboBox)
        {
            StyleComboBox(comboBox, 360);
        }

        control.Width = 360;
        panel.Children.Add(control);
    }

    private IBrush RoleBrush(string role)
    {
        return role switch
        {
            "Manager" => MakeBrush("#6ea8ff"),
            "Chef" => MakeBrush("#e6be4a"),
            "Customer" => GreenBrush,
            _ => AccentBrush
        };
    }

    private static IBrush MakeBrush(string hex)
    {
        return new SolidColorBrush(Color.Parse(hex));
    }

    private void AddUser()
    {
        if (!TryReadUserForm(true, out User user))
        {
            return;
        }

        repository.AddUser(user);
        ClearUserForm();
    }

    private void UpdateUser()
    {
        if (string.IsNullOrWhiteSpace(userIdBox.Text))
        {
            ShowMessage("Select a user first.");
            return;
        }

        if (!TryReadUserForm(false, out User user))
        {
            return;
        }

        user.UserId = int.Parse(userIdBox.Text);
        repository.UpdateUser(user, !string.IsNullOrWhiteSpace(userPasswordBox.Text));
    }

    private bool TryReadUserForm(bool isNewUser, out User user)
    {
        user = new User();

        if (string.IsNullOrWhiteSpace(userLoginBox.Text) ||
            string.IsNullOrWhiteSpace(userNameBox.Text) ||
            string.IsNullOrWhiteSpace(userPhoneBox.Text) ||
            userRoleBox.SelectedItem == null)
        {
            ShowMessage("Login ID, full name, phone and role are required.");
            return false;
        }

        if (isNewUser && string.IsNullOrWhiteSpace(userPasswordBox.Text))
        {
            ShowMessage("Password is required for a new user.");
            return false;
        }

        if (!decimal.TryParse(userWalletBox.Text, out decimal wallet) || wallet < 0)
        {
            ShowMessage("Wallet balance must be a valid positive number.");
            return false;
        }

        user.LoginId = userLoginBox.Text.Trim();
        user.PasswordHash = string.IsNullOrWhiteSpace(userPasswordBox.Text) ? "" : PasswordService.Hash(userPasswordBox.Text);
        user.FullName = userNameBox.Text.Trim();
        user.Phone = userPhoneBox.Text.Trim();
        user.Role = userRoleBox.SelectedItem.ToString() ?? "";
        user.WalletBalance = wallet;
        user.IsActive = userActiveBox.IsChecked == true;
        return true;
    }

    private void ClearUserForm()
    {
        userIdBox.Text = "";
        userLoginBox.Text = "";
        userPasswordBox.Text = "";
        userNameBox.Text = "";
        userPhoneBox.Text = "";
        userRoleBox.SelectedIndex = -1;
        userWalletBox.Text = "0.00";
        userActiveBox.IsChecked = true;
    }

    private void SaveProfile()
    {
        if (currentUser == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(ownNameBox.Text) ||
            string.IsNullOrWhiteSpace(ownEmailBox.Text) ||
            string.IsNullOrWhiteSpace(ownPhoneBox.Text))
        {
            ShowMessage("Full name, email and phone are required.");
            return;
        }

        string? passwordHash = string.IsNullOrWhiteSpace(ownPasswordBox.Text) ? null : PasswordService.Hash(ownPasswordBox.Text);
        repository.UpdateOwnProfile(currentUser.UserId, ownNameBox.Text.Trim(), ownEmailBox.Text.Trim(), ownPhoneBox.Text.Trim(), passwordHash);
        currentUser = repository.GetUser(currentUser.UserId);
        ownPasswordBox.Text = "";
        ShowMessage("Profile saved.");
        ShowPage("My Profile");
    }

    private async void ShowMessage(string message)
    {
        Window dialog = new()
        {
            Title = "Gr8Food",
            Width = 360,
            Height = 150,
            Background = BackgroundBrush,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        StackPanel panel = new() { Margin = new Thickness(20), Spacing = 18 };
        panel.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.White });
        Button ok = PrimaryButton("OK", 80);
        ok.HorizontalAlignment = HorizontalAlignment.Center;
        ok.Click += (_, _) => dialog.Close();
        panel.Children.Add(ok);
        Border wrapper = Card(new Thickness(16));
        wrapper.Child = panel;
        dialog.Content = wrapper;
        await dialog.ShowDialog(this);
    }
}

public class User
{
    public int UserId { get; set; }
    public string LoginId { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Role { get; set; } = "";
    public decimal WalletBalance { get; set; }
    public bool IsActive { get; set; }
}

public class SalesReportRow
{
    public int OrderId { get; set; }
    public string OrderDate { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string ChefName { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public string MenuItemName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
}

public static class PasswordService
{
    public static string Hash(string password)
    {
        using SHA256 sha = SHA256.Create();
        byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
        return string.Concat(bytes.Select(item => item.ToString("x2")));
    }
}

public static class Database
{
    public static string FilePath => Path.Combine(AppContext.BaseDirectory, "gr8food.db");
    public static string ConnectionString => $"Data Source={FilePath}";

    public static void Initialize()
    {
        using SqliteConnection connection = new(ConnectionString);
        connection.Open();

        Execute(connection, @"
CREATE TABLE IF NOT EXISTS Users (
    UserId INTEGER PRIMARY KEY AUTOINCREMENT,
    LoginId TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    FullName TEXT NOT NULL,
    Phone TEXT NOT NULL,
    Role TEXT NOT NULL,
    WalletBalance REAL NOT NULL DEFAULT 0,
    IsActive INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS Categories (
    CategoryId INTEGER PRIMARY KEY AUTOINCREMENT,
    CategoryName TEXT NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS MenuItems (
    MenuItemId INTEGER PRIMARY KEY AUTOINCREMENT,
    CategoryId INTEGER NOT NULL,
    ItemName TEXT NOT NULL,
    Price REAL NOT NULL,
    IsAvailable INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS Orders (
    OrderId INTEGER PRIMARY KEY AUTOINCREMENT,
    CustomerId INTEGER NOT NULL,
    ChefId INTEGER NULL,
    OrderDate TEXT NOT NULL,
    Status TEXT NOT NULL,
    TotalAmount REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS OrderItems (
    OrderItemId INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderId INTEGER NOT NULL,
    MenuItemId INTEGER NOT NULL,
    Quantity INTEGER NOT NULL,
    UnitPrice REAL NOT NULL
);");

        if (Count(connection, "Users") > 0)
        {
            return;
        }

        Seed(connection);
    }

    private static void Seed(SqliteConnection connection)
    {
        Execute(connection, $@"
INSERT INTO Users (LoginId, PasswordHash, FullName, Phone, Role, WalletBalance, IsActive) VALUES
('admin', '{PasswordService.Hash("admin123")}', 'Admin User', '+60 12-345 6789', 'System Admin', 0, 1),
('sarah@gr8.com', '{PasswordService.Hash("manager123")}', 'Sarah Lim', '+60 12-111 1111', 'Manager', 0, 1),
('ali@gr8.com', '{PasswordService.Hash("chef123")}', 'Chef Ali', '+60 12-222 2222', 'Chef', 0, 1),
('john@email.com', '{PasswordService.Hash("customer123")}', 'John Tan', '+60 12-333 3333', 'Customer', 100, 1),
('priya@email.com', '{PasswordService.Hash("customer123")}', 'Priya K', '+60 12-444 4444', 'Customer', 80, 0);

INSERT INTO Categories (CategoryName) VALUES ('Breakfast'), ('Lunch'), ('Dinner'), ('Snacks'), ('Drinks');

INSERT INTO MenuItems (CategoryId, ItemName, Price, IsAvailable) VALUES
(1, 'Nasi Lemak', 6.50, 1),
(2, 'Chicken Rice', 9.00, 1),
(3, 'Spaghetti Bolognese', 14.50, 1),
(4, 'French Fries', 5.00, 1),
(5, 'Iced Lemon Tea', 3.50, 1);

INSERT INTO Orders (CustomerId, ChefId, OrderDate, Status, TotalAmount) VALUES
(4, 3, date('now', 'start of month', '+4 days'), 'Completed', 15.50),
(5, 3, date('now', 'start of month', '+11 days'), 'Completed', 17.00),
(4, 3, date('now', 'start of month', '+17 days'), 'In Progress', 14.50);

INSERT INTO OrderItems (OrderId, MenuItemId, Quantity, UnitPrice) VALUES
(1, 1, 1, 6.50),
(1, 2, 1, 9.00),
(2, 4, 2, 5.00),
(2, 5, 2, 3.50),
(3, 3, 1, 14.50);");
    }

    private static long Count(SqliteConnection connection, string table)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {table}";
        return (long)(command.ExecuteScalar() ?? 0L);
    }

    private static void Execute(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}

public class AdminRepository
{
    public User? Login(string loginId, string passwordHash)
    {
        using SqliteConnection connection = new(Database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM Users WHERE LoginId = $loginId AND PasswordHash = $passwordHash AND IsActive = 1";
        command.Parameters.AddWithValue("$loginId", loginId);
        command.Parameters.AddWithValue("$passwordHash", passwordHash);
        using SqliteDataReader reader = command.ExecuteReader();
        return reader.Read() ? MapUser(reader) : null;
    }

    public User? GetUser(int userId)
    {
        using SqliteConnection connection = new(Database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM Users WHERE UserId = $userId";
        command.Parameters.AddWithValue("$userId", userId);
        using SqliteDataReader reader = command.ExecuteReader();
        return reader.Read() ? MapUser(reader) : null;
    }

    public List<User> GetUsers()
    {
        List<User> result = new();
        using SqliteConnection connection = new(Database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM Users ORDER BY Role, FullName";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(MapUser(reader));
        }

        return result;
    }

    public int CountOrders()
    {
        return Count("Orders");
    }

    public int CountMenuItems()
    {
        return Count("MenuItems");
    }

    public void AddUser(User user)
    {
        using SqliteConnection connection = new(Database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO Users (LoginId, PasswordHash, FullName, Phone, Role, WalletBalance, IsActive)
VALUES ($loginId, $passwordHash, $fullName, $phone, $role, $wallet, $active)";
        AddUserParameters(command, user, true);
        command.ExecuteNonQuery();
    }

    public void UpdateUser(User user, bool updatePassword)
    {
        using SqliteConnection connection = new(Database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = updatePassword
            ? @"UPDATE Users SET LoginId = $loginId, PasswordHash = $passwordHash, FullName = $fullName, Phone = $phone, Role = $role, WalletBalance = $wallet, IsActive = $active WHERE UserId = $userId"
            : @"UPDATE Users SET LoginId = $loginId, FullName = $fullName, Phone = $phone, Role = $role, WalletBalance = $wallet, IsActive = $active WHERE UserId = $userId";
        command.Parameters.AddWithValue("$userId", user.UserId);
        AddUserParameters(command, user, updatePassword);
        command.ExecuteNonQuery();
    }

    public void RemoveUser(int userId)
    {
        using SqliteConnection connection = new(Database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE Users SET IsActive = 0 WHERE UserId = $userId";
        command.Parameters.AddWithValue("$userId", userId);
        command.ExecuteNonQuery();
    }

    public void UpdateOwnProfile(int userId, string fullName, string loginId, string phone, string? passwordHash)
    {
        using SqliteConnection connection = new(Database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = passwordHash == null
            ? "UPDATE Users SET FullName = $fullName, LoginId = $loginId, Phone = $phone WHERE UserId = $userId"
            : "UPDATE Users SET FullName = $fullName, LoginId = $loginId, Phone = $phone, PasswordHash = $passwordHash WHERE UserId = $userId";
        command.Parameters.AddWithValue("$userId", userId);
        command.Parameters.AddWithValue("$fullName", fullName);
        command.Parameters.AddWithValue("$loginId", loginId);
        command.Parameters.AddWithValue("$phone", phone);
        if (passwordHash != null)
        {
            command.Parameters.AddWithValue("$passwordHash", passwordHash);
        }

        command.ExecuteNonQuery();
    }

    public List<string> GetCategories()
    {
        return ReadTextList("SELECT CategoryName FROM Categories ORDER BY CategoryName");
    }

    public List<string> GetChefs()
    {
        return ReadTextList("SELECT FullName FROM Users WHERE Role = 'Chef' AND IsActive = 1 ORDER BY FullName");
    }

    public List<SalesReportRow> GetSalesReport(int? month, int? year, string? category, string? chef)
    {
        List<SalesReportRow> result = new();
        using SqliteConnection connection = new(Database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = @"
SELECT o.OrderId, o.OrderDate, customer.FullName AS CustomerName, chef.FullName AS ChefName,
       c.CategoryName, mi.ItemName, oi.Quantity, oi.Quantity * oi.UnitPrice AS LineTotal
FROM Orders o
JOIN Users customer ON o.CustomerId = customer.UserId
LEFT JOIN Users chef ON o.ChefId = chef.UserId
JOIN OrderItems oi ON o.OrderId = oi.OrderId
JOIN MenuItems mi ON oi.MenuItemId = mi.MenuItemId
JOIN Categories c ON mi.CategoryId = c.CategoryId
WHERE o.Status = 'Completed'
  AND ($month IS NULL OR CAST(strftime('%m', o.OrderDate) AS INTEGER) = $month)
  AND ($year IS NULL OR CAST(strftime('%Y', o.OrderDate) AS INTEGER) = $year)
  AND ($category IS NULL OR c.CategoryName = $category)
  AND ($chef IS NULL OR chef.FullName = $chef)
ORDER BY o.OrderDate DESC, o.OrderId DESC";
        command.Parameters.AddWithValue("$month", month == null ? DBNull.Value : month);
        command.Parameters.AddWithValue("$year", year == null ? DBNull.Value : year);
        command.Parameters.AddWithValue("$category", category == null ? DBNull.Value : category);
        command.Parameters.AddWithValue("$chef", chef == null ? DBNull.Value : chef);

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new SalesReportRow
            {
                OrderId = reader.GetInt32(0),
                OrderDate = reader.GetString(1),
                CustomerName = reader.GetString(2),
                ChefName = reader.IsDBNull(3) ? "Unassigned" : reader.GetString(3),
                CategoryName = reader.GetString(4),
                MenuItemName = reader.GetString(5),
                Quantity = reader.GetInt32(6),
                LineTotal = Convert.ToDecimal(reader.GetDouble(7))
            });
        }

        return result;
    }

    private int Count(string table)
    {
        using SqliteConnection connection = new(Database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {table}";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private List<string> ReadTextList(string sql)
    {
        List<string> result = new();
        using SqliteConnection connection = new(Database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(reader.GetString(0));
        }

        return result;
    }

    private static void AddUserParameters(SqliteCommand command, User user, bool includePassword)
    {
        command.Parameters.AddWithValue("$loginId", user.LoginId);
        command.Parameters.AddWithValue("$fullName", user.FullName);
        command.Parameters.AddWithValue("$phone", user.Phone);
        command.Parameters.AddWithValue("$role", user.Role);
        command.Parameters.AddWithValue("$wallet", user.WalletBalance);
        command.Parameters.AddWithValue("$active", user.IsActive ? 1 : 0);
        if (includePassword)
        {
            command.Parameters.AddWithValue("$passwordHash", user.PasswordHash);
        }
    }

    private static User MapUser(SqliteDataReader reader)
    {
        return new User
        {
            UserId = Convert.ToInt32(reader["UserId"]),
            LoginId = reader["LoginId"].ToString() ?? "",
            PasswordHash = reader["PasswordHash"].ToString() ?? "",
            FullName = reader["FullName"].ToString() ?? "",
            Phone = reader["Phone"].ToString() ?? "",
            Role = reader["Role"].ToString() ?? "",
            WalletBalance = Convert.ToDecimal(reader["WalletBalance"]),
            IsActive = Convert.ToInt32(reader["IsActive"]) == 1
        };
    }
}
