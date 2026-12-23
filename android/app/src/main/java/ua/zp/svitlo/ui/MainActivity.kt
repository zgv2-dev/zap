package ua.zp.svitlo.ui

import android.appwidget.AppWidgetManager
import android.content.Intent
import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.SystemBarStyle
import androidx.activity.enableEdgeToEdge
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.material3.pulltorefresh.PullToRefreshBox
import androidx.compose.material3.pulltorefresh.PullToRefreshDefaults
import androidx.compose.material3.pulltorefresh.rememberPullToRefreshState
import androidx.compose.runtime.*
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.input.nestedscroll.nestedScroll
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.foundation.gestures.detectTapGestures
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.LifecycleResumeEffect
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.launch
import kotlinx.coroutines.withTimeoutOrNull
import ua.zp.svitlo.data.*
import ua.zp.svitlo.ui.theme.ZapTheme
import ua.zp.svitlo.ui.theme.ZapThemeId
import ua.zp.svitlo.widget.canExactAlarm
import ua.zp.svitlo.widget.redrawAll

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        // Opened as a widget "configure" screen: report OK right away so backing out never removes the widget.
        val widgetId = intent.getIntExtra(AppWidgetManager.EXTRA_APPWIDGET_ID, AppWidgetManager.INVALID_APPWIDGET_ID)
            .takeIf { it != AppWidgetManager.INVALID_APPWIDGET_ID }
        widgetId?.let {
            setResult(RESULT_OK, Intent().putExtra(AppWidgetManager.EXTRA_APPWIDGET_ID, it))
            ua.zp.svitlo.widget.PlacedWidgets.add(this, intArrayOf(it)) // the launcher is placing this one
        }

        // Read once up front so the first frame is already in the chosen theme (a tiny DataStore read).
        val initialTheme = kotlinx.coroutines.runBlocking { Prefs.get(this@MainActivity).theme }
        enableEdgeToEdge()
        setContent {
            val themeId by remember { Prefs.flow(this).map { it.theme } }.collectAsStateWithLifecycle(initialTheme)
            val theme = ZapThemeId.of(themeId)
            val dark = theme.pal(androidx.compose.foundation.isSystemInDarkTheme()).dark
            // Always-dark themes on a light phone still need light status / nav bar icons.
            LaunchedEffect(dark) {
                val bars = if (dark) SystemBarStyle.dark(android.graphics.Color.TRANSPARENT)
                else SystemBarStyle.light(android.graphics.Color.TRANSPARENT, android.graphics.Color.TRANSPARENT)
                enableEdgeToEdge(statusBarStyle = bars, navigationBarStyle = bars)
            }
            ZapTheme(theme) { Screen(widgetId) { finish() } }
        }
    }
}

@OptIn(ExperimentalMaterial3ExpressiveApi::class, ExperimentalMaterial3Api::class, ExperimentalLayoutApi::class)
@Composable
private fun Screen(configureWidgetId: Int?, finish: () -> Unit) {
    val ctx = LocalContext.current
    val scope = rememberCoroutineScope()
    val flow = remember { Prefs.flow(ctx) }
    val settings by flow.collectAsStateWithLifecycle(Settings())
    val updates: UpdateViewModel = viewModel()
    val addresses: AddressViewModel = viewModel()
    val now = rememberNow()

    // Re-checked on every resume: the user may have just granted it in system settings.
    var canExact by remember { mutableStateOf(canExactAlarm(ctx)) }
    LifecycleResumeEffect(Unit) {
        canExact = canExactAlarm(ctx)
        if (canExact) scope.launch { redrawAll(ctx) } // reschedule the alarm as exact
        onPauseOrDispose { }
    }
    // Fresh schedules and an update check every time the app is opened.
    LaunchedEffect(Unit) { RefreshWorker.refreshNow(ctx); updates.check() }

    var selectedId by rememberSaveable { mutableStateOf<String?>(null) }
    val place = settings.places.firstOrNull { it.id == selectedId } ?: settings.places.firstOrNull()
    val schedule = place?.let { settings.schedules[it.queue] }

    var refreshing by remember { mutableStateOf(false) }
    fun refresh() = scope.launch {
        refreshing = true
        val before = schedule?.fetchedAtEpochMs
        RefreshWorker.refreshNow(ctx)
        // Done when new data lands (or give up after 15 s, e.g. offline).
        withTimeoutOrNull(15_000) { flow.first { s -> place == null || s.schedules[place.queue]?.fetchedAtEpochMs != before } }
        refreshing = false
    }

    // Tapping empty space, starting to scroll, or closing the keyboard (Back) drops text focus.
    val focus = androidx.compose.ui.platform.LocalFocusManager.current
    val imeOpen = WindowInsets.isImeVisible
    LaunchedEffect(imeOpen) { if (!imeOpen) focus.clearFocus() }
    val dropFocusOnDrag = remember(focus) {
        object : androidx.compose.ui.input.nestedscroll.NestedScrollConnection {
            override fun onPreScroll(available: androidx.compose.ui.geometry.Offset, source: androidx.compose.ui.input.nestedscroll.NestedScrollSource): androidx.compose.ui.geometry.Offset {
                if (source == androidx.compose.ui.input.nestedscroll.NestedScrollSource.UserInput) focus.clearFocus()
                return androidx.compose.ui.geometry.Offset.Zero
            }
        }
    }

    // Undo for a removed address: puts the same label and queue back.
    val snackbar = remember { SnackbarHostState() }
    fun removed(p: Place) = scope.launch {
        if (snackbar.showSnackbar("Адресу видалено", "Скасувати", duration = SnackbarDuration.Long) == SnackbarResult.ActionPerformed) {
            Prefs.addPlace(ctx, p.label, p.queue); redrawAll(ctx)
        }
    }

    val pull = rememberPullToRefreshState()
    PullToRefreshBox(
        isRefreshing = refreshing, onRefresh = { refresh() }, state = pull,
        modifier = Modifier.fillMaxSize().background(MaterialTheme.colorScheme.surface)
            .pointerInput(Unit) { detectTapGestures { focus.clearFocus() } }
            .nestedScroll(dropFocusOnDrag),
        indicator = {
            PullToRefreshDefaults.LoadingIndicator(state = pull, isRefreshing = refreshing,
                modifier = Modifier.align(Alignment.TopCenter).padding(WindowInsets.statusBars.asPaddingValues()))
        },
    ) {
        Column(
            Modifier.fillMaxSize()
                // Content follows the finger while pulling, springs back on release.
                .graphicsLayer { translationY = pull.distanceFraction.coerceIn(0f, 1.5f) * 56.dp.toPx() }
                .verticalScroll(rememberScrollState())
                .windowInsetsPadding(WindowInsets.safeDrawing.only(WindowInsetsSides.Horizontal + WindowInsetsSides.Vertical))
                .imePadding()
                .padding(horizontal = 12.dp),
            verticalArrangement = Arrangement.spacedBy(12.dp),
        ) {
            var i = 0
            Header(place, onRefresh = { refresh() }, modifier = Modifier.riseIn(i++))
            OldAppCard(Modifier.riseIn(i++))
            UpdateBanner(updates, Modifier.riseIn(i++))
            configureWidgetId?.let { id ->
                WidgetPlaceChooser(settings.places, Modifier.riseIn(i++)) { p ->
                    scope.launch { Prefs.setWidgetPlace(ctx, id, p.id); redrawAll(ctx); finish() }
                }
            }
            // The app revolves around the widget: live preview, add button, its settings first.
            WidgetPreview(settings, place, now, Modifier.riseIn(i++))
            PinWidgetButton(Modifier.riseIn(i++))
            WidgetSettings(settings, canExact, Modifier.riseIn(i++))
            ThemePicker(settings.theme, Modifier.riseIn(i++))
            if (schedule != null) {
                ScheduleCard(schedule, now, Modifier.riseIn(i++))
                OutageList(schedule, now, Modifier.riseIn(i++))
            } else if (place != null) {
                Section(Modifier.riseIn(i++)) { Text("Завантаження графіка…", style = MaterialTheme.typography.titleMedium); LoadingIndicator() }
            }
            AddressCard(settings, place, addresses, onSelect = { selectedId = it }, onRemoved = ::removed, modifier = Modifier.riseIn(i++))
            UpdateSection(updates, Modifier.riseIn(i++))
            Disclaimer(Modifier.riseIn(i++))
            Spacer(Modifier.height(12.dp))
        }
        SnackbarHost(snackbar, Modifier.align(Alignment.BottomCenter).navigationBarsPadding().padding(12.dp))
        // Status-bar scrim so scrolled content doesn't run under the clock and icons.
        Box(Modifier.fillMaxWidth().windowInsetsTopHeight(WindowInsets.statusBars).background(MaterialTheme.colorScheme.surface.copy(alpha = 0.92f)))
    }
}
