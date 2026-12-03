\ Y# Compiler - Cross-Platform Native UI Target Emitters
\ Targets: mac (Swift/SwiftUI), linux/bsd (GTK4 Vala), windows (C# WinUI 3)
\ Written in ANS Forth / Gforth

0 constant TARGET-MAC
1 constant TARGET-LINUX
2 constant TARGET-BSD
3 constant TARGET-WINDOWS

TARGET-MAC value app-target

\ ============================================================================
\ Shared Target Helpers
\ ============================================================================

: emit-indent ( n -- )
  0 ?do s"     " emit-str loop ;

: emit-escaped-str-literal { addr u -- }
  s\" \"" emit-str
  u 0 ?do
    addr i + c@ emit-escaped-byte
  loop
  s\" \"" emit-str ;

: emit-target-type { ty lang -- }
  lang TARGET-MAC = if
    ty TY-STR = if s" String" else s" Int" then emit-str
  else lang TARGET-WINDOWS = if
    ty TY-STR = if s" string" else s" long" then emit-str
  else
    \ Vala (Linux/BSD)
    ty TY-STR = if s" string" else s" int64" then emit-str
  then then ;

: emit-target-default { ty lang -- }
  ty TY-STR = if
    s\" \"\"" emit-str
  else
    s" 0" emit-str
  then ;

\ ============================================================================
\ 1. macOS Target: Swift / SwiftUI
\ ============================================================================

: emit-swift-bk-stmt { idx ind -- }
  bs-kind idx cells + @ { k }
  bs-lhs-a idx cells + @ { la }
  bs-lhs-u idx cells + @ { lu }
  bs-rhs-a idx cells + @ { ra }
  bs-rhs-u idx cells + @ { ru }
  bs-extra idx cells + @ { ex }

  k BKS-STORE = if
    ind emit-indent
    s" var " emit-str la lu emit-str s" : " emit-str
    ex TARGET-MAC emit-target-type
    s"  = " emit-str
    ru 0> if ra ru emit-str else ex TARGET-MAC emit-target-default then
    emit-nl exit
  then
  k BKS-ASSIGN = if
    ind emit-indent
    la lu emit-str s"  = " emit-str ra ru emit-str emit-nl exit
  then
  k BKS-PRINT = if
    ind emit-indent
    s" print(" emit-str ra ru emit-str s" )" emit-line exit
  then
  k BKS-RETURN = if
    ind emit-indent
    s" return " emit-str ra ru emit-str emit-nl exit
  then
  k BKS-CALL = if
    ind emit-indent
    la lu emit-str
    ru 0> if ra ru emit-str else s" ()" emit-str then
    emit-nl exit
  then
  k BKS-IF = if
    ind emit-indent
    s" if " emit-str ra ru emit-str s"  {" emit-line exit
  then
  k BKS-ELSE = if
    ind 1- emit-indent s" } else {" emit-line exit
  then
  k BKS-ENDIF = if
    ind 1- emit-indent s" }" emit-line exit
  then ;

: emit-swift-backend ( -- )
  s" final class YSharpBackend: ObservableObject {" emit-line
  av-count 0 ?do
    1 emit-indent
    av-const? i cells + @ if s" let " else s" @Published var " then emit-str
    av-name-a i cells + @ av-name-u i cells + @ emit-str
    s" : " emit-str
    av-type i cells + @ TARGET-MAC emit-target-type
    s"  = " emit-str
    av-init-u i cells + @ 0> if
      av-init-a i cells + @ av-init-u i cells + @ emit-str
    else
      av-type i cells + @ TARGET-MAC emit-target-default
    then
    emit-nl
  loop
  emit-nl
  bp-count 0 ?do
    1 emit-indent
    s" func " emit-str
    bp-name-a i cells + @ bp-name-u i cells + @ emit-str
    s" (" emit-str
    bp-pcnt i cells + @ { pc }
    pc 0 ?do
      j max-bk-params * i + { slot }
      i 0> if s" , " emit-str then
      s" _ " emit-str
      bp-pname-a slot cells + @ bp-pname-u slot cells + @ emit-str
      s" : " emit-str
      bp-pty slot cells + @ TARGET-MAC emit-target-type
    loop
    s" )" emit-str
    bp-ret-ty i cells + @ dup TY-VOID <> if
      s"  -> " emit-str TARGET-MAC emit-target-type
    else drop then
    s"  {" emit-line
    2 { cur-ind }
    bp-stmt-s i cells + @ { st }
    bp-stmt-n i cells + @ { cnt }
    cnt 0 ?do
      st i + { sidx }
      bs-kind sidx cells + @ BKS-ENDIF = if cur-ind 1- to cur-ind then
      sidx cur-ind emit-swift-bk-stmt
      bs-kind sidx cells + @ BKS-IF = if cur-ind 1+ to cur-ind then
    loop
    1 emit-indent s" }" emit-line
  loop
  s" }" emit-line emit-nl ;

: emit-swift-ui-elem { eidx -- }
  ue-kind eidx cells + @ { k }
  ue-text-a eidx cells + @ { ta }
  ue-text-u eidx cells + @ { tu }
  ue-extra-a eidx cells + @ { ea }
  ue-extra-u eidx cells + @ { eu }
  ue-src-kind eidx cells + @ { sk }

  k UI-TITLE = if
    4 emit-indent s" Text(" emit-str ta tu emit-escaped-str-literal
    s" ).font(.system(size: " emit-str style-title-size emit-num
    s" , weight: .bold))" emit-line exit
  then
  k UI-DIVIDER = if
    4 emit-indent s" Divider()" emit-line exit
  then
  k UI-TEXT = if
    4 emit-indent s" Text(" emit-str ta tu emit-escaped-str-literal
    s" ).font(.system(size: " emit-str style-font-size emit-num s" ))" emit-line exit
  then
  k UI-BUTTON = if
    4 emit-indent s" Button(" emit-str ta tu emit-escaped-str-literal
    s" ) { backend." emit-str ea eu emit-str s" () }" emit-line
    5 emit-indent s" .frame(minWidth: " emit-str style-btn-w emit-num
    s" , minHeight: " emit-str style-btn-h emit-num s" )" emit-line
    5 emit-indent s" .buttonStyle(.borderedProminent)" emit-line exit
  then
  k UI-INPUT = if
    4 emit-indent s" TextField(" emit-str ta tu emit-escaped-str-literal
    s" , text: $backend." emit-str ea eu emit-str s" ).textFieldStyle(.roundedBorder)" emit-line exit
  then
  k UI-SEGMENTED-LIST = if
    sk SRC-PATH = if
      4 emit-indent s" YSharpSegmentedListView(items: listDirectory(" emit-str
      ea eu emit-escaped-str-literal s" ))" emit-line
    else
      4 emit-indent s" YSharpSegmentedListView(items: backend." emit-str
      ea eu emit-str s" ())" emit-line
    then
    exit
  then
  k UI-GRID = if
    sk SRC-PATH = if
      4 emit-indent s" YSharpGridView(items: listDirectory(" emit-str
      ea eu emit-escaped-str-literal s" ))" emit-line
    else
      4 emit-indent s" YSharpGridView(items: backend." emit-str
      ea eu emit-str s" ())" emit-line
    then
    exit
  then ;

: emit-swift-app ( -- )
  s" // Generated by Y# (ysharp) Forth Compiler -> Swift/SwiftUI (macOS)" emit-line
  s" import SwiftUI" emit-line
  s" import AppKit" emit-line emit-nl

  s" struct YSharpEntry: Identifiable {" emit-line
  s"     let id = UUID()" emit-line
  s"     let name: String" emit-line
  s"     let path: String" emit-line
  s"     let icon: NSImage" emit-line
  s" }" emit-line emit-nl

  s" func listDirectory(_ path: String) -> [YSharpEntry] {" emit-line
  s"     let fm = FileManager.default" emit-line
  s"     guard let names = try? fm.contentsOfDirectory(atPath: path) else { return [] }" emit-line
  s\"     return names.filter { !$0.hasPrefix(\".\") }.sorted().map { name in" emit-line
  s"         let full = (path as NSString).appendingPathComponent(name)" emit-line
  s"         return YSharpEntry(name: name, path: full, icon: NSWorkspace.shared.icon(forFile: full))" emit-line
  s"     }" emit-line
  s" }" emit-line emit-nl

  s" struct YSharpSegmentedListView: View {" emit-line
  s"     let items: [YSharpEntry]" emit-line
  s"     var body: some View {" emit-line
  s"         List(items) { item in" emit-line
  s"             HStack(spacing: 10) {" emit-line
  s"                 Image(nsImage: item.icon).resizable().frame(width: 20, height: 20)" emit-line
  s"                 Text(item.name).font(.system(size: " emit-str style-font-size emit-num s" ))" emit-line
  s"             }" emit-line
  s"         }" emit-line
  s"         .listStyle(.inset(alternatesRowBackgrounds: true))" emit-line
  s"     }" emit-line
  s" }" emit-line emit-nl

  s" struct YSharpGridView: View {" emit-line
  s"     let items: [YSharpEntry]" emit-line
  s"     let columns = [GridItem(.adaptive(minimum: 110), spacing: 16)]" emit-line
  s"     var body: some View {" emit-line
  s"         ScrollView {" emit-line
  s"             LazyVGrid(columns: columns, spacing: 16) {" emit-line
  s"                 ForEach(items) { item in" emit-line
  s"                     VStack(spacing: 6) {" emit-line
  s"                         Image(nsImage: item.icon).resizable().frame(width: 56, height: 56)" emit-line
  s"                         Text(item.name).font(.system(size: 12)).lineLimit(2).multilineTextAlignment(.center)" emit-line
  s"                     }" emit-line
  s"                     .padding(8)" emit-line
  s"                 }" emit-line
  s"             }" emit-line
  s"             .padding(12)" emit-line
  s"         }" emit-line
  s"     }" emit-line
  s" }" emit-line emit-nl

  emit-swift-backend

  s" struct ContentView: View {" emit-line
  s"     @StateObject private var backend = YSharpBackend()" emit-line
  sc-count 0> if
    s"     @State private var selectedTab: String? = " emit-str
    sc-label-a @ sc-label-u @ emit-escaped-str-literal emit-nl
  else
    s"     @State private var selectedTab: String? = nil" emit-line
  then
  s"     private let sidebarItems: [String] = [" emit-str
  sc-count 0 ?do
    i 0> if s" , " emit-str then
    sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal
  loop
  s" ]" emit-line emit-nl

  s"     var body: some View {" emit-line
  s"         NavigationSplitView {" emit-line
  s"             List(sidebarItems, id: \.self, selection: $selectedTab) { item in" emit-line
  s\"                 Label(item, systemImage: item == \"Apps\" ? \"square.grid.2x2\" : \"folder\")" emit-line
  s"             }" emit-line
  s"             .navigationSplitViewColumnWidth(min: 160, ideal: " emit-str style-sidebar-w emit-num s" )" emit-line
  s"         } detail: {" emit-line
  s"             VStack(alignment: .leading, spacing: 12) {" emit-line
  s"                 switch selectedTab {" emit-line
  sc-count 0 ?do
    s"                 case " emit-str
    sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal
    s" :" emit-line
    sc-elem-start i cells + @ { es }
    sc-elem-count i cells + @ { ec }
    ec 0 ?do
      es i + emit-swift-ui-elem
    loop
  loop
  s"                 default:" emit-line
  s\"                     Text(\"Select an item from the sidebar\").foregroundColor(.secondary)" emit-line
  s"                 }" emit-line
  s"             }" emit-line
  s"             .padding(16)" emit-line
  s"             .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)" emit-line
  s"         }" emit-line
  s"     }" emit-line
  s" }" emit-line emit-nl

  s" @main struct YSharpApp: App {" emit-line
  s"     init() {" emit-line
  s"         NSApplication.shared.setActivationPolicy(.regular)" emit-line
  s"         NSApplication.shared.activate(ignoringOtherApps: true)" emit-line
  s"     }" emit-line
  s"     var body: some Scene {" emit-line
  s"         WindowGroup(" emit-str style-app-title emit-escaped-str-literal s" ) {" emit-line
  s"             ContentView()" emit-line
  s"         }" emit-line
  s"         .defaultSize(width: " emit-str style-win-w emit-num s" , height: " emit-str style-win-h emit-num s" )" emit-line
  s"     }" emit-line
  s" }" emit-line ;

\ ============================================================================
\ 2. Linux & BSD Target: GTK4 / Libadwaita (Vala)
\ ============================================================================

: emit-vala-app ( -- )
  s" // Generated by Y# (ysharp) Forth Compiler -> GTK4 / Libadwaita Vala (Linux/BSD)" emit-line
  s" using Gtk;" emit-line
  s" using Adw;" emit-line emit-nl

  s" public class YSharpBackend : Object {" emit-line
  av-count 0 ?do
    1 emit-indent s" public " emit-str
    av-type i cells + @ TARGET-LINUX emit-target-type s"  " emit-str
    av-name-a i cells + @ av-name-u i cells + @ emit-str s"  = " emit-str
    av-init-u i cells + @ 0> if
      av-init-a i cells + @ av-init-u i cells + @ emit-str
    else
      av-type i cells + @ TARGET-LINUX emit-target-default
    then
    s" ;" emit-line
  loop
  bp-count 0 ?do
    1 emit-indent s" public " emit-str
    bp-ret-ty i cells + @ dup TY-VOID = if drop s" void" emit-str else TARGET-LINUX emit-target-type then
    s"  " emit-str bp-name-a i cells + @ bp-name-u i cells + @ emit-str s" () {}" emit-line
  loop
  s" }" emit-line emit-nl

  s" public class YSharpApp : Adw.Application {" emit-line
  s"     private YSharpBackend backend = new YSharpBackend();" emit-line
  s\"     public YSharpApp() { Object(application_id: \"org.ysharp.app\"); }" emit-line emit-nl
  s"     private string[] list_dir(string path) {" emit-line
  s"         var items = new GenericArray<string>();" emit-line
  s"         try {" emit-line
  s"             var dir = Dir.open(path, 0);" emit-line
  s"             string? name;" emit-line
  s"             while ((name = dir.read_name()) != null) {" emit-line
  s\"                 if (!name.has_prefix(\".\")) items.add(name);" emit-line
  s"             }" emit-line
  s"         } catch (Error e) {}" emit-line
  s"         return items.data;" emit-line
  s"     }" emit-line emit-nl

  s"     protected override void activate() {" emit-line
  s"         var win = new Adw.ApplicationWindow(this);" emit-line
  s"         win.title = " emit-str style-app-title emit-escaped-str-literal s" ;" emit-line
  s"         win.set_default_size(" emit-str style-win-w emit-num s" , " emit-str style-win-h emit-num s" );" emit-line
  s"         var paned = new Gtk.Paned(Gtk.Orientation.HORIZONTAL);" emit-line
  s"         paned.position = " emit-str style-sidebar-w emit-num s" ;" emit-line
  s"         var sidebar = new Gtk.ListBox();" emit-line
  s"         var stack = new Gtk.Stack();" emit-line
  sc-count 0 ?do
    s"         var lbl_" emit-str i emit-num s"  = new Gtk.Label(" emit-str
    sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal s" );" emit-line
    s"         sidebar.append(lbl_" emit-str i emit-num s" );" emit-line
    s"         var page_" emit-str i emit-num s"  = new Gtk.Box(Gtk.Orientation.VERTICAL, 10);" emit-line
    sc-elem-start i cells + @ { es }
    sc-elem-count i cells + @ { ec }
    ec 0 ?do
      es i + { eidx }
      ue-kind eidx cells + @ { k }
      ue-text-a eidx cells + @ { ta }
      ue-text-u eidx cells + @ { tu }
      ue-extra-a eidx cells + @ { ea }
      ue-extra-u eidx cells + @ { eu }
      k UI-TITLE = if
        s"         var t_" emit-str eidx emit-num s"  = new Gtk.Label(" emit-str ta tu emit-escaped-str-literal s" );" emit-line
        s\"         t_" emit-str eidx emit-num s\" .add_css_class(\"title-1\");" emit-line
        s"         page_" emit-str j emit-num s" .append(t_" emit-str eidx emit-num s" );" emit-line
      else k UI-DIVIDER = if
        s"         page_" emit-str j emit-num s" .append(new Gtk.Separator(Gtk.Orientation.HORIZONTAL));" emit-line
      else k UI-TEXT = if
        s"         page_" emit-str j emit-num s" .append(new Gtk.Label(" emit-str ta tu emit-escaped-str-literal s" ));" emit-line
      else k UI-BUTTON = if
        s"         var b_" emit-str eidx emit-num s"  = new Gtk.Button.with_label(" emit-str ta tu emit-escaped-str-literal s" );" emit-line
        s"         b_" emit-str eidx emit-num s" .clicked.connect(() => { backend." emit-str ea eu emit-str s" (); });" emit-line
        s"         page_" emit-str j emit-num s" .append(b_" emit-str eidx emit-num s" );" emit-line
      else k UI-SEGMENTED-LIST = if
        s"         var lb_" emit-str eidx emit-num s"  = new Gtk.ListBox();" emit-line
        s\"         lb_" emit-str eidx emit-num s\" .add_css_class(\"boxed-list\");" emit-line
        s"         foreach (var entry in list_dir(" emit-str ea eu emit-escaped-str-literal s" )) { lb_" emit-str eidx emit-num s" .append(new Gtk.Label(entry)); }" emit-line
        s"         page_" emit-str j emit-num s" .append(lb_" emit-str eidx emit-num s" );" emit-line
      else k UI-GRID = if
        s"         var fb_" emit-str eidx emit-num s"  = new Gtk.FlowBox();" emit-line
        s"         foreach (var entry in list_dir(" emit-str ea eu emit-escaped-str-literal s" )) { fb_" emit-str eidx emit-num s" .append(new Gtk.Label(entry)); }" emit-line
        s"         page_" emit-str j emit-num s" .append(fb_" emit-str eidx emit-num s" );" emit-line
      then then then then then then
    loop
    s"         stack.add_named(page_" emit-str i emit-num s" , " emit-str
    sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal s" );" emit-line
  loop
  s"         sidebar.row_selected.connect((row) => { if (row != null) stack.set_visible_child_name(((Gtk.Label)row.get_child()).label); });" emit-line
  s"         paned.start_child = sidebar;" emit-line
  s"         paned.end_child = stack;" emit-line
  s"         win.content = paned;" emit-line
  s"         win.present();" emit-line
  s"     }" emit-line
  s"     public static int main(string[] args) { return new YSharpApp().run(args); }" emit-line
  s" }" emit-line ;

\ ============================================================================
\ 3. Windows Target: C# / WinUI 3
\ ============================================================================

: emit-winui-app ( -- )
  s" // Generated by Y# (ysharp) Forth Compiler -> C# / WinUI 3 (Windows)" emit-line
  s" using System;" emit-line
  s" using System.IO;" emit-line
  s" using System.Linq;" emit-line
  s" using Microsoft.UI.Xaml;" emit-line
  s" using Microsoft.UI.Xaml.Controls;" emit-line emit-nl

  s" namespace YSharpApp {" emit-line
  s"     public class YSharpBackend {" emit-line
  av-count 0 ?do
    2 emit-indent s" public " emit-str
    av-type i cells + @ TARGET-WINDOWS emit-target-type s"  " emit-str
    av-name-a i cells + @ av-name-u i cells + @ emit-str s"  { get; set; } = " emit-str
    av-init-u i cells + @ 0> if
      av-init-a i cells + @ av-init-u i cells + @ emit-str
    else
      av-type i cells + @ TARGET-WINDOWS emit-target-default
    then
    s" ;" emit-line
  loop
  bp-count 0 ?do
    2 emit-indent s" public " emit-str
    bp-ret-ty i cells + @ dup TY-VOID = if drop s" void" emit-str else TARGET-WINDOWS emit-target-type then
    s"  " emit-str bp-name-a i cells + @ bp-name-u i cells + @ emit-str s" () {}" emit-line
  loop
  s"     }" emit-line emit-nl

  s"     public sealed class MainWindow : Window {" emit-line
  s"         private readonly YSharpBackend backend = new YSharpBackend();" emit-line
  s"         private readonly StackPanel detailPanel = new StackPanel { Spacing = 12, Margin = new Thickness(16) };" emit-line
  s"         public MainWindow() {" emit-line
  s"             Title = " emit-str style-app-title emit-escaped-str-literal s" ;" emit-line
  s"             var nav = new NavigationView { PaneDisplayMode = NavigationViewPaneDisplayMode.Left, OpenPaneLength = " emit-str style-sidebar-w emit-num s"  };" emit-line
  sc-count 0 ?do
    s"             nav.MenuItems.Add(new NavigationViewItem { Content = " emit-str
    sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal
    s" , Tag = " emit-str
    sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal
    s"  });" emit-line
  loop
  s"             nav.Content = new ScrollViewer { Content = detailPanel };" emit-line
  s"             nav.SelectionChanged += (s, e) => RenderPage((e.SelectedItem as NavigationViewItem)?.Tag?.ToString());" emit-line
  s"             Content = nav;" emit-line
  s"         }" emit-line emit-nl

  s"         private string[] ListDirectory(string path) => Directory.Exists(path) ? Directory.GetFileSystemEntries(path).Select(Path.GetFileName).OrderBy(x => x).ToArray() : Array.Empty<string>();" emit-line emit-nl

  s"         private void RenderPage(string tag) {" emit-line
  s"             detailPanel.Children.Clear();" emit-line
  s"             switch (tag) {" emit-line
  sc-count 0 ?do
    s"                 case " emit-str
    sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal
    s" :" emit-line
    sc-elem-start i cells + @ { es }
    sc-elem-count i cells + @ { ec }
    ec 0 ?do
      es i + { eidx }
      ue-kind eidx cells + @ { k }
      ue-text-a eidx cells + @ { ta }
      ue-text-u eidx cells + @ { tu }
      ue-extra-a eidx cells + @ { ea }
      ue-extra-u eidx cells + @ { eu }
      k UI-TITLE = if
        s"                     detailPanel.Children.Add(new TextBlock { Text = " emit-str ta tu emit-escaped-str-literal s" , FontSize = " emit-str style-title-size emit-num s"  });" emit-line
      else k UI-DIVIDER = if
        s"                     detailPanel.Children.Add(new MenuFlyoutSeparator());" emit-line
      else k UI-TEXT = if
        s"                     detailPanel.Children.Add(new TextBlock { Text = " emit-str ta tu emit-escaped-str-literal s" , FontSize = " emit-str style-font-size emit-num s"  });" emit-line
      else k UI-BUTTON = if
        s"                     var btn_" emit-str eidx emit-num s"  = new Button { Content = " emit-str ta tu emit-escaped-str-literal s" , MinWidth = " emit-str style-btn-w emit-num s" , MinHeight = " emit-str style-btn-h emit-num s"  };" emit-line
        s"                     btn_" emit-str eidx emit-num s" .Click += (s, e) => backend." emit-str ea eu emit-str s" ();" emit-line
        s"                     detailPanel.Children.Add(btn_" emit-str eidx emit-num s" );" emit-line
      else k UI-SEGMENTED-LIST = if
        s"                     detailPanel.Children.Add(new ListView { ItemsSource = ListDirectory(" emit-str ea eu emit-escaped-str-literal s" ) });" emit-line
      else k UI-GRID = if
        s"                     detailPanel.Children.Add(new GridView { ItemsSource = ListDirectory(" emit-str ea eu emit-escaped-str-literal s" ) });" emit-line
      then then then then then then
    loop
    s"                     break;" emit-line
  loop
  s"             }" emit-line
  s"         }" emit-line
  s"     }" emit-line
  s" }" emit-line ;

: emit-target-app ( -- )
  app-target TARGET-MAC = if emit-swift-app exit then
  app-target TARGET-WINDOWS = if emit-winui-app exit then
  emit-vala-app ;
