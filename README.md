# SimpVid Gist (WinUI 3 Port)

> [!NOTE]
> Both humans and Generative AI were involved in the development of this software.
>
> Synced with [SimpVid Gist WPF](https://github.com/RationalZombie/SimpVid_Gist_WPF) v1.6

Here is a sample of this app running on Windows 11:

<img width="291" height="1036" alt="Screenshot showing successful extraction of transcript, customizable system prompt and summary" src="https://github.com/user-attachments/assets/fc338291-052c-46bc-adc6-549a6969d59c" />



> [!TIP]
> You have to prepare your own AI API key for summarization.

## TL;DR
A lightweight YouTube video transcript extraction and AI-powered summarization tool developed on the **WinUI 3 (Windows App SDK)** platform. **Seamlessly migrated from a classic WPF architecture**, this project blends the modern Windows 11 design language with smooth, asynchronous network processing. For more information, visit [the SimpVid Gist WPF official repository](https://github.com/RationalZombie/SimpVid_Gist_WPF)

---

## 🚀 Features

* **Efficient Transcript Extraction**: Powered by the `YoutubeExplode` library, you can select a subtitle language with one click simply by entering a YouTube video URL or ID.
* **Universal AI Summarization**: Built-in OpenAI-compatible universal HTTP request wrapper. It supports custom **AI Base URLs** and **Model Names**, allowing perfect integration with mainstream large language model APIs such as DeepSeek, Alibaba Cloud Tongyi Qwen (DashScope), and OpenAI.
* **Modern UI Layout**: Utilizes native WinUI 3 controls with adaptive grids and compact `Spacing` typography, delivering a smoother interactive experience that aligns with Windows 11 visual design guidelines.
* **Video titles**: The app displays the title when available and sends it with the transcript to the selected AI endpoint. Suggested export filenames include the export time.
* **Repeat Summarization**: After summarization, the button displays “Re-summarize Transcript”.
* **Native Window Controls**: Uses WinUI 3's system close, minimize, and maximize buttons.

---

## 🛠️ Tech Stack & Dependencies

* **Framework**: .NET 10 / Windows App SDK (WinUI 3)
* **Core Dependencies**:
* `YoutubeExplode` (For parsing YouTube videos and transcript streams)
* `System.Text.Json` (For high-performance parsing and streaming deserialization of AI JSON responses)
* `Microsoft.UI.Xaml` (The core WinUI 3 UI component library)

---

## 📦 Getting Started

### 1. Prerequisites

* **OS**: Windows 10, version 1809 (Build 17763) or higher / Windows 11
* **IDE**: Visual Studio 2026 (Requires the ".NET Desktop Development" and "Universal Windows Platform Development" workloads)

### 2. Build with [SimpVid Core](https://github.com/RationalZombie/SimpVid_Core)

Clone both repositories into the same parent directory. Skip any repository you already have and make sure both checkouts are up to date.

```sh
git clone https://github.com/RationalZombie/SimpVid_Core.git
git clone https://github.com/RationalZombie/SimpVid_Gist_WinUI3.git
```

Open `SimpVid_Gist_WinUI3.slnx` in Visual Studio, restore NuGet packages, and select `SimpVid_Gist_WinUI3` as the startup project. Select the target architecture and press **F5**. Core builds through a project reference.

### 3. AI API Configuration

This tool supports any API endpoint that complies with the standard OpenAI format.

---

## 🔧 Key Notes on Migrating from WPF to WinUI 3

If you are maintaining or doing secondary development based on the original WPF version, please pay close attention to the following underlying platform changes:

1. **Window Sizing and Title Configuration**:
WinUI 3 removes the ability to define `Width` and `Height` directly within XAML. This project achieves precise control over the `AppWindow` dimensions by calling the `WinRT.Interop` interface in the `MainWindow.xaml.cs` constructor to retrieve the underlying `WindowHandle`.
2. **Modern Popups Replacing Traditional MessageBox**:
WPF's `MessageBox.Show` is no longer available in WinUI 3. This project encapsulates an asynchronous `ContentDialog` helper method named `ShowMessageDialogAsync`, which explicitly sets `XamlRoot = this.Content.XamlRoot` to comply with modern WinUI 3 modal dialog standards.



## Special Thanks
[Linux.do](https://linux.do/)
