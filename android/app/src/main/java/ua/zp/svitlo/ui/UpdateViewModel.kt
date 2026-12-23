package ua.zp.svitlo.ui

import androidx.compose.runtime.*
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import kotlinx.coroutines.launch
import ua.zp.svitlo.update.UpdateInfo
import ua.zp.svitlo.update.Updates

/** One update state for the whole screen: the top banner and the in-place card both read it. */
class UpdateViewModel : ViewModel() {
    var available by mutableStateOf<UpdateInfo?>(null); private set
    var progress by mutableStateOf<Float?>(null); private set
    /** "Остання версія" after a manual check that found nothing, or an error. */
    var message by mutableStateOf<String?>(null); private set
    var checking by mutableStateOf(false); private set

    /** [manual]: from the settings row, so also report "up to date" and errors. */
    fun check(manual: Boolean = false) = viewModelScope.launch {
        checking = true
        runCatching { Updates.check() }
            .onSuccess { available = it; if (manual) message = if (it == null) "Остання версія" else null }
            .onFailure { if (manual) message = "Не вдалося перевірити: ${it.message}" }
        checking = false
    }

    fun install(ctx: android.content.Context) {
        val info = available ?: return
        if (progress != null) return
        viewModelScope.launch {
            message = null; progress = 0f
            runCatching { Updates.download(ctx, info) { progress = it } }
                .onSuccess { Updates.install(ctx, it) }
                .onFailure { message = "Не вдалося завантажити: ${it.message}" }
            progress = null
        }
    }
}

