# 🖥️ WinWidgets

> **Enhance your Windows desktop with beautiful, functional, and minimal widgets.**

WinWidgets is a collection of modern desktop widgets built with WPF and .NET. Designed to blend seamlessly with Windows 11/10 aesthetics, providing you with essential information at a glance.

![Banner](https://via.placeholder.com/1200x400?text=WinWidgets+Preview) 
*(Screenshots coming soon!)*

## ✨ Features

-   **🕒 Clock Widgets**: Multiple styles including Hybrid, Solar, Roman, Vertical, and Neon.
-   **⛅ Weather Widget**: Real-time weather updates directly on your desktop.
-   **📅 Calendar Widget**: A sleek, customizable calendar view.
-   **📝 Notes Widget**: Quick sticky notes to keep track of your tasks.
-   **⚡ High Performance**: Lightweight and optimized for minimal system resource usage.

## 🚀 Installation & Usage

You can install WinWidgets directly from the source code.

### Prerequisites

-   OS: Windows 10 (Build 19041) or later / Windows 11
-   [Obtain the Latest .NET SDK](https://dotnet.microsoft.com/download) (Project targets .NET 10.0 Preview / .NET 9.0)
-   [Git](https://git-scm.com/downloads)

### 📥 Steps to Install

1.  **Clone the Repository**
    Open your terminal (PowerShell, CMD, or Git Bash) and run:
    ```bash
    git clone https://github.com/utkarsh-roy/WinWidgets.git
    cd WinWidgets
    ```

2.  **Build the Project**
    Restore dependencies and build the solution:
    ```bash
    dotnet build
    ```

3.  **Run the Widgets**
    Navigate to the build output directory (usually `bin/Debug/net10.0-windows...`) and run the executable:
    ```bash
    cd WinWidgets/bin/Debug/net10.0-windows10.0.19041.0
    ./WinWidgets.exe
    ```
    *Alternatively, you can open the project in Visual Studio 2022 and click "Start".*

## 🤝 Contributing

Contributions are welcome! If you have a cool widget idea or a bug fix:

1.  Fork the Project
2.  Create your Feature Branch (`git checkout -b feature/AmazingWidget`)
3.  Commit your Changes (`git commit -m 'Add some AmazingWidget'`)
4.  Push to the Branch (`git push origin feature/AmazingWidget`)
5.  Open a Pull Request

## 📄 License

Distributed under the MIT License. See `LICENSE` for more information.

---

<p align="center">
  Made with ❤️ by <a href="https://github.com/utkarsh-roy">Utkarsh Roy</a>
</p>
