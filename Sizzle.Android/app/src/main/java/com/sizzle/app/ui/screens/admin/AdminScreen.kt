package com.sizzle.app.ui.screens.admin

import androidx.annotation.StringRes
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.statusBarsPadding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.LazyListScope
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.filled.ArrowDownward
import androidx.compose.material.icons.filled.ArrowUpward
import androidx.compose.material.icons.outlined.Delete
import androidx.compose.material.icons.outlined.Search
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Checkbox
import androidx.compose.material3.CheckboxDefaults
import androidx.compose.material3.DropdownMenu
import androidx.compose.material3.DropdownMenuItem
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.PrimaryScrollableTabRow
import androidx.compose.material3.Tab
import androidx.compose.material3.TabRowDefaults
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import coil.compose.AsyncImage
import com.sizzle.app.AppContainer
import com.sizzle.app.R
import com.sizzle.app.data.RecipeEvent
import com.sizzle.app.data.api.ApiClient
import com.sizzle.app.data.api.ApiFailure
import com.sizzle.app.data.api.message
import com.sizzle.app.data.api.runApi
import com.sizzle.app.data.model.AdEarningListItem
import com.sizzle.app.data.model.BanRequest
import com.sizzle.app.data.model.LOG_SEVERITIES
import com.sizzle.app.data.model.LogEntry
import com.sizzle.app.data.model.PageResponse
import com.sizzle.app.data.model.Recipe
import com.sizzle.app.data.model.SubscriptionOrderListItem
import com.sizzle.app.data.model.UserListItem
import com.sizzle.app.data.MediaFiles
import com.sizzle.app.ui.appViewModel
import com.sizzle.app.ui.components.AlertBox
import com.sizzle.app.ui.components.ConfirmDialog
import com.sizzle.app.ui.components.ErrorView
import com.sizzle.app.ui.components.FieldShape
import com.sizzle.app.ui.components.Loader
import com.sizzle.app.ui.components.SecondaryButton
import com.sizzle.app.ui.components.StatusKind
import com.sizzle.app.ui.components.StatusView
import com.sizzle.app.ui.components.UserAvatar
import com.sizzle.app.ui.components.sizzleFieldColors
import com.sizzle.app.ui.currentUserId
import com.sizzle.app.ui.formatDate
import com.sizzle.app.ui.formatDateTime
import com.sizzle.app.ui.navigation.Navigator
import com.sizzle.app.ui.parseApiInstant
import com.sizzle.app.ui.screens.premium.money
import com.sizzle.app.ui.screens.premium.planName
import com.sizzle.app.ui.screens.support.Badge
import com.sizzle.app.ui.screens.support.BadgeTone
import com.sizzle.app.ui.screens.support.TicketList
import com.sizzle.app.ui.screens.support.TicketListViewModel
import com.sizzle.app.ui.theme.Sizzle
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch
import java.time.Instant
import java.time.temporal.ChronoUnit

private const val PAGE_SIZE = 20
private const val SEARCH_DELAY_MS = 350L

/** Paging, search and sort of one admin list; sort values are the API's enum names. */
data class ListQuery(
    val pageIndex: Int,
    val pageSize: Int,
    val search: String?,
    val sortBy: String,
    val sortDirection: String,
    /** A list-specific filter, e.g. the log level. */
    val filter: String?,
)

data class SortOption(val value: String, @param:StringRes val label: Int)

/** State of one searchable, sortable admin list, loaded a page at a time ("Show more"). */
class PagedListViewModel<T>(
    val sortOptions: List<SortOption>,
    initialSort: String,
    initialDirection: String = "Desc",
    private val pageSize: Int = PAGE_SIZE,
    private val fetch: suspend (ListQuery) -> PageResponse<T>,
) : ViewModel() {
    var items by mutableStateOf<List<T>>(emptyList())
        private set
    var total by mutableStateOf<Int?>(null)
        private set
    var loading by mutableStateOf(false)
        private set
    var failure by mutableStateOf<ApiFailure?>(null)
        private set
    var search by mutableStateOf("")
        private set
    var sortBy by mutableStateOf(initialSort)
        private set
    var sortDirection by mutableStateOf(initialDirection)
        private set
    var filter by mutableStateOf<String?>(null)
        private set

    private var nextPage = 0
    private var job: Job? = null
    private var searchJob: Job? = null

    init {
        reload()
    }

    fun reload() {
        searchJob?.cancel()
        nextPage = 0
        items = emptyList()
        total = null
        load()
    }

    fun loadMore() {
        if (!loading) load()
    }

    fun updateSearch(text: String) {
        search = text
        searchJob?.cancel()
        searchJob = viewModelScope.launch {
            delay(SEARCH_DELAY_MS)
            reload()
        }
    }

    fun sort(value: String) {
        if (sortBy != value) {
            sortBy = value
            reload()
        }
    }

    fun toggleDirection() {
        sortDirection = if (sortDirection == "Asc") "Desc" else "Asc"
        reload()
    }

    fun updateFilter(value: String?) {
        if (filter != value) {
            filter = value
            reload()
        }
    }

    fun replace(match: (T) -> Boolean, change: (T) -> T) {
        items = items.map { if (match(it)) change(it) else it }
    }

    fun remove(match: (T) -> Boolean) {
        val before = items.size
        items = items.filterNot(match)
        total = total?.minus(before - items.size)
    }

    private fun load() {
        job?.cancel()
        loading = true
        failure = null
        val page = nextPage
        val query = ListQuery(page, pageSize, search.trim().ifEmpty { null }, sortBy, sortDirection, filter)
        job = viewModelScope.launch {
            runApi { fetch(query) }
                .onSuccess {
                    items = if (page == 0) it.data else items + it.data
                    total = it.totalSize
                    nextPage = page + 1
                }
                .onFailure { failure = it as ApiFailure }
            loading = false
        }
    }
}

/** Ban, unban and delete: one action at a time, its error shown above the list. */
class AdminActionsViewModel(private val container: AppContainer) : ViewModel() {
    var busyId by mutableStateOf<String?>(null)
        private set
    var failure by mutableStateOf<ApiFailure?>(null)
        private set

    fun clearFailure() {
        failure = null
    }

    fun ban(userId: String, days: Int?, reason: String, onDone: () -> Unit) =
        run(userId, { container.api.banUser(userId, BanRequest(days, reason.trim())) }, onDone)

    fun unban(userId: String, onDone: () -> Unit) = run(userId, { container.api.unbanUser(userId) }, onDone)

    fun deleteRecipe(recipeId: String, onDone: () -> Unit) = run(recipeId, { container.api.deleteRecipe(recipeId) }) {
        container.recipeEvents.emit(RecipeEvent.Deleted(recipeId))
        onDone()
    }

    private fun run(id: String, call: suspend () -> Unit, onDone: () -> Unit) {
        if (busyId != null) return
        busyId = id
        failure = null
        viewModelScope.launch {
            runApi { call() }.onSuccess { onDone() }.onFailure { failure = it as ApiFailure }
            busyId = null
        }
    }
}

private enum class AdminTab(@param:StringRes val label: Int) {
    Users(R.string.admin_tab_users),
    Tickets(R.string.admin_tab_tickets),
    Recipes(R.string.admin_tab_recipes),
    Orders(R.string.admin_tab_orders),
    Payouts(R.string.admin_tab_payouts),
    Logs(R.string.admin_tab_logs),
}

@Composable
fun AdminScreen(navigator: Navigator) {
    val c = Sizzle.colors
    var tab by rememberSaveable { mutableIntStateOf(0) }
    val actions = appViewModel(key = "admin-actions") { AdminActionsViewModel(it) }

    Column(Modifier.fillMaxSize().background(c.background).statusBarsPadding().navigationBarsPadding()) {
        Row(Modifier.padding(horizontal = 8.dp, vertical = 8.dp), verticalAlignment = Alignment.CenterVertically) {
            IconButton(onClick = navigator::back) {
                Icon(Icons.AutoMirrored.Filled.ArrowBack, stringResource(R.string.nav_back), tint = c.text)
            }
            Text(stringResource(R.string.admin_title), style = MaterialTheme.typography.headlineSmall)
        }
        PrimaryScrollableTabRow(
            selectedTabIndex = tab,
            containerColor = c.background,
            contentColor = c.text,
            edgePadding = 12.dp,
            indicator = {
                TabRowDefaults.PrimaryIndicator(Modifier.tabIndicatorOffset(tab, matchContentSize = true), color = c.accent)
            },
            divider = { HorizontalDivider(color = c.border) },
        ) {
            AdminTab.entries.forEachIndexed { index, item ->
                Tab(
                    selected = tab == index,
                    onClick = { tab = index; actions.clearFailure() },
                    text = { Text(stringResource(item.label)) },
                    selectedContentColor = c.accentText,
                    unselectedContentColor = c.muted,
                )
            }
        }
        actions.failure?.let { AlertBox(it.message(), Modifier.padding(start = 16.dp, end = 16.dp, top = 8.dp)) }
        Box(Modifier.weight(1f)) {
            when (AdminTab.entries[tab]) {
                AdminTab.Users -> UsersTab(actions, navigator)
                AdminTab.Tickets -> {
                    val vm = appViewModel(key = "admin-tickets") { TicketListViewModel(it) }
                    TicketList(vm, admin = true, onOpen = { navigator.ticket(it.id) })
                }
                AdminTab.Recipes -> RecipesTab(actions, navigator)
                AdminTab.Orders -> OrdersTab()
                AdminTab.Payouts -> PayoutsTab()
                AdminTab.Logs -> LogsTab()
            }
        }
    }
}

// Users

private fun UserListItem.isBanned(): Boolean = isBannedForever ||
    bannedUntilUtc?.let(::parseApiInstant)?.isAfter(Instant.now()) == true

@Composable
private fun UsersTab(actions: AdminActionsViewModel, navigator: Navigator) {
    val list = appViewModel(key = "admin-users") { container ->
        PagedListViewModel(
            sortOptions = listOf(
                SortOption("Name", R.string.admin_sort_name),
                SortOption("Email", R.string.admin_sort_email),
                SortOption("BannedUntilUtc", R.string.admin_sort_ban),
            ),
            initialSort = "Name",
            initialDirection = "Asc",
        ) { q -> container.api.getUsers(q.pageIndex, q.pageSize, q.search, q.sortBy, q.sortDirection) }
    }
    val me = currentUserId()
    // Not saveable (UserListItem is not Parcelable); the dialog closes on process death.
    var banning by remember { mutableStateOf<UserListItem?>(null) }
    var unbanning by rememberSaveable { mutableStateOf<String?>(null) }

    AdminList(list, R.string.admin_search_users) { user ->
        val c = Sizzle.colors
        Row(
            Modifier.fillMaxWidth().clickable { navigator.user(user.id) }.padding(horizontal = 16.dp, vertical = 10.dp),
            verticalAlignment = Alignment.CenterVertically,
        ) {
            UserAvatar(user.name.ifBlank { user.email }, user.imageUrl, size = 40.dp)
            Column(Modifier.weight(1f).padding(horizontal = 12.dp), verticalArrangement = Arrangement.spacedBy(2.dp)) {
                Text(user.name, fontWeight = FontWeight.SemiBold, maxLines = 1, overflow = TextOverflow.Ellipsis)
                Text(user.email, color = c.muted, style = MaterialTheme.typography.bodySmall, maxLines = 1, overflow = TextOverflow.Ellipsis)
                when {
                    user.isBannedForever -> Badge(stringResource(R.string.admin_banned_forever), BadgeTone.Bad)
                    user.isBanned() -> Badge(stringResource(R.string.admin_banned_until, formatDateTime(user.bannedUntilUtc!!)), BadgeTone.Bad)
                    else -> Badge(stringResource(R.string.admin_active), BadgeTone.Good)
                }
            }
            if (user.id != me) {
                val busy = actions.busyId == user.id
                if (user.isBanned()) {
                    TextButton(onClick = { unbanning = user.id }, enabled = !busy) {
                        Text(stringResource(R.string.admin_unban), color = c.accentText)
                    }
                } else {
                    TextButton(onClick = { banning = user }, enabled = !busy) {
                        Text(stringResource(R.string.admin_ban), color = c.danger)
                    }
                }
            }
        }
    }

    banning?.let { user ->
        BanDialog(
            user = user,
            busy = actions.busyId == user.id,
            failure = actions.failure,
            onDismiss = { banning = null },
            onBan = { days, reason ->
                actions.ban(user.id, days, reason) {
                    list.replace({ it.id == user.id }) {
                        it.copy(
                            isBannedForever = days == null,
                            bannedUntilUtc = days?.let { d -> Instant.now().plus(d.toLong(), ChronoUnit.DAYS).toString() },
                        )
                    }
                    banning = null
                }
            },
        )
    }
    unbanning?.let { id ->
        val user = list.items.firstOrNull { it.id == id }
        ConfirmDialog(
            text = stringResource(R.string.admin_confirm_unban, user?.name.orEmpty()),
            confirm = stringResource(R.string.admin_unban),
            onConfirm = {
                actions.unban(id) {
                    list.replace({ it.id == id }) { it.copy(isBannedForever = false, bannedUntilUtc = null) }
                }
            },
            onDismiss = { unbanning = null },
        )
    }
}

@Composable
private fun BanDialog(
    user: UserListItem,
    busy: Boolean,
    failure: ApiFailure?,
    onDismiss: () -> Unit,
    onBan: (days: Int?, reason: String) -> Unit,
) {
    val c = Sizzle.colors
    var forever by rememberSaveable { mutableStateOf(false) }
    var days by rememberSaveable { mutableStateOf("7") }
    var reason by rememberSaveable { mutableStateOf("") }
    val dayCount = days.toIntOrNull()?.takeIf { it >= 1 }
    val valid = reason.isNotBlank() && (forever || dayCount != null)
    AlertDialog(
        onDismissRequest = { if (!busy) onDismiss() },
        title = { Text(stringResource(R.string.admin_ban_title, user.name)) },
        text = {
            Column(verticalArrangement = Arrangement.spacedBy(12.dp)) {
                Text(user.email, color = c.muted, style = MaterialTheme.typography.bodyMedium)
                Row(
                    Modifier.fillMaxWidth().clip(RoundedCornerShape(10.dp)).clickable { forever = !forever },
                    verticalAlignment = Alignment.CenterVertically,
                ) {
                    Checkbox(forever, { forever = it }, colors = CheckboxDefaults.colors(checkedColor = c.accent))
                    Text(stringResource(R.string.admin_ban_forever))
                }
                if (!forever) {
                    OutlinedTextField(
                        value = days,
                        onValueChange = { days = it.filter(Char::isDigit).take(5) },
                        label = { Text(stringResource(R.string.admin_ban_days)) },
                        singleLine = true,
                        isError = dayCount == null,
                        keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
                        shape = FieldShape,
                        colors = sizzleFieldColors(),
                        modifier = Modifier.fillMaxWidth(),
                    )
                }
                OutlinedTextField(
                    value = reason,
                    onValueChange = { reason = it.take(500) },
                    label = { Text(stringResource(R.string.admin_ban_reason)) },
                    placeholder = { Text(stringResource(R.string.admin_ban_reason_hint)) },
                    minLines = 2,
                    maxLines = 5,
                    shape = FieldShape,
                    colors = sizzleFieldColors(),
                    modifier = Modifier.fillMaxWidth(),
                )
                failure?.let { AlertBox(it.message()) }
            }
        },
        confirmButton = {
            TextButton(onClick = { onBan(if (forever) null else dayCount, reason) }, enabled = valid && !busy) {
                Text(stringResource(R.string.admin_ban), color = c.danger)
            }
        },
        dismissButton = { TextButton(onClick = onDismiss, enabled = !busy) { Text(stringResource(R.string.common_cancel)) } },
        containerColor = c.surface,
    )
}

// Recipes

@Composable
private fun RecipesTab(actions: AdminActionsViewModel, navigator: Navigator) {
    val list = appViewModel(key = "admin-recipes") { container ->
        PagedListViewModel(
            sortOptions = listOf(
                SortOption("CreationDate", R.string.admin_sort_created),
                SortOption("LikeCount", R.string.admin_sort_likes),
            ),
            initialSort = "CreationDate",
        ) { q ->
            container.api.getRecipes(q.pageIndex, q.pageSize, search = q.search, sortBy = q.sortBy, sortDirection = q.sortDirection)
        }
    }
    var deleting by rememberSaveable { mutableStateOf<String?>(null) }

    AdminList(list, R.string.admin_search_recipes) { recipe ->
        RecipeRow(recipe, busy = actions.busyId == recipe.id, onOpen = { navigator.recipe(recipe.id) }, onDelete = { deleting = recipe.id })
    }

    deleting?.let { id ->
        val recipe = list.items.firstOrNull { it.id == id }
        ConfirmDialog(
            text = stringResource(R.string.recipe_confirm_delete, recipe?.name.orEmpty()),
            confirm = stringResource(R.string.common_delete),
            onConfirm = { actions.deleteRecipe(id) { list.remove { it.id == id } } },
            onDismiss = { deleting = null },
        )
    }
}

@Composable
private fun RecipeRow(recipe: Recipe, busy: Boolean, onOpen: () -> Unit, onDelete: () -> Unit) {
    val c = Sizzle.colors
    Row(
        Modifier.fillMaxWidth().clickable(onClick = onOpen).padding(start = 16.dp, end = 4.dp, top = 10.dp, bottom = 10.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Box(Modifier.size(48.dp).clip(RoundedCornerShape(8.dp)).background(c.surface3)) {
            val url = recipe.fileUrl
            if (url != null && !MediaFiles.isVideoUrl(url)) {
                AsyncImage(ApiClient.mediaUrl(url), null, contentScale = ContentScale.Crop, modifier = Modifier.fillMaxSize())
            }
        }
        Column(Modifier.weight(1f).padding(horizontal = 12.dp), verticalArrangement = Arrangement.spacedBy(2.dp)) {
            Text(recipe.name, fontWeight = FontWeight.SemiBold, maxLines = 1, overflow = TextOverflow.Ellipsis)
            Text(recipe.userName, color = c.muted, style = MaterialTheme.typography.bodySmall, maxLines = 1)
            Text(
                stringResource(R.string.admin_recipe_stats, recipe.likeCount, recipe.viewCount, formatDate(recipe.creationDate)),
                color = c.muted, style = MaterialTheme.typography.labelSmall,
            )
        }
        IconButton(onClick = onDelete, enabled = !busy) {
            Icon(Icons.Outlined.Delete, stringResource(R.string.common_delete), tint = c.danger)
        }
    }
}

// Subscription orders

@Composable
private fun OrdersTab() {
    val list = appViewModel(key = "admin-orders") { container ->
        PagedListViewModel(
            sortOptions = listOf(
                SortOption("CreatedAt", R.string.admin_sort_created),
                SortOption("ExpiresAt", R.string.admin_sort_expires),
                SortOption("Amount", R.string.admin_sort_amount),
                SortOption("UserEmail", R.string.admin_sort_email),
            ),
            initialSort = "CreatedAt",
        ) { q -> container.api.getSubscriptionOrders(q.pageIndex, q.pageSize, q.search, q.sortBy, q.sortDirection) }
    }
    AdminList(list, R.string.admin_search_email) { order -> OrderRow(order) }
}

@Composable
private fun OrderRow(order: SubscriptionOrderListItem) {
    val c = Sizzle.colors
    Row(Modifier.fillMaxWidth().padding(horizontal = 16.dp, vertical = 10.dp), verticalAlignment = Alignment.CenterVertically) {
        Column(Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(2.dp)) {
            Text(order.userEmail, fontWeight = FontWeight.SemiBold, maxLines = 1, overflow = TextOverflow.Ellipsis)
            Text(
                "${planName(order.plan)} · ${formatDateTime(order.createdAt)}",
                color = c.muted, style = MaterialTheme.typography.bodySmall,
            )
            if (order.startsAt != null || order.expiresAt != null) {
                Text(
                    stringResource(
                        R.string.admin_order_period,
                        order.startsAt?.let { formatDate(it) } ?: "—",
                        order.expiresAt?.let { formatDate(it) } ?: "—",
                    ),
                    color = c.muted, style = MaterialTheme.typography.labelSmall,
                )
            }
        }
        Column(horizontalAlignment = Alignment.End, verticalArrangement = Arrangement.spacedBy(4.dp)) {
            Text(money(order.amount, order.currency), fontWeight = FontWeight.Bold)
            if (order.isPaid) {
                Badge(stringResource(R.string.admin_paid), BadgeTone.Good)
            } else {
                Badge(stringResource(R.string.admin_unpaid), BadgeTone.Accent)
            }
        }
    }
}

// Ad earnings

@Composable
private fun PayoutsTab() {
    val list = appViewModel(key = "admin-payouts") { container ->
        PagedListViewModel(
            sortOptions = listOf(
                SortOption("CreatedAt", R.string.admin_sort_created),
                SortOption("Amount", R.string.admin_sort_amount),
                SortOption("AdViewCount", R.string.admin_sort_views),
                SortOption("UserEmail", R.string.admin_sort_email),
            ),
            initialSort = "CreatedAt",
        ) { q -> container.api.getAdEarnings(q.pageIndex, q.pageSize, q.search, q.sortBy, q.sortDirection) }
    }
    AdminList(list, R.string.admin_search_email) { earning -> EarningRow(earning) }
}

@Composable
private fun EarningRow(earning: AdEarningListItem) {
    val c = Sizzle.colors
    Row(Modifier.fillMaxWidth().padding(horizontal = 16.dp, vertical = 10.dp), verticalAlignment = Alignment.CenterVertically) {
        Column(Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(2.dp)) {
            Text(earning.userEmail, fontWeight = FontWeight.SemiBold, maxLines = 1, overflow = TextOverflow.Ellipsis)
            Text(
                stringResource(R.string.payouts_ad_views, earning.adViewCount.toString()) + " · " + formatDateTime(earning.createdAt),
                color = c.muted, style = MaterialTheme.typography.bodySmall,
            )
            Text(
                earning.stripeTransferId, color = c.muted, fontFamily = FontFamily.Monospace,
                style = MaterialTheme.typography.labelSmall, maxLines = 1, overflow = TextOverflow.Ellipsis,
            )
        }
        Text(money(earning.amount, earning.currency), fontWeight = FontWeight.Bold, modifier = Modifier.padding(start = 12.dp))
    }
}

// Logs

@Composable
private fun LogsTab() {
    val list = appViewModel(key = "admin-logs") { container ->
        PagedListViewModel(
            sortOptions = listOf(
                SortOption("TimestampUtc", R.string.admin_sort_time),
                SortOption("Severity", R.string.admin_sort_severity),
            ),
            initialSort = "TimestampUtc",
            pageSize = 50,
        ) { q -> container.api.getLogs(q.pageIndex, q.pageSize, q.search, q.sortBy, q.sortDirection, q.filter) }
    }
    AdminList(
        list,
        R.string.admin_search_logs,
        extraFilter = {
            ChoiceButton(
                current = list.filter ?: stringResource(R.string.admin_any_level),
                options = listOf<Pair<String?, String>>(null to stringResource(R.string.admin_any_level)) + LOG_SEVERITIES.map { it to it },
                onPick = list::updateFilter,
            )
        },
    ) { entry -> LogRow(entry) }
}

@Composable
private fun LogRow(entry: LogEntry) {
    val c = Sizzle.colors
    Column(Modifier.fillMaxWidth().padding(horizontal = 16.dp, vertical = 8.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
        Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            Badge(
                LOG_SEVERITIES.getOrElse(entry.severity) { entry.severity.toString() },
                when {
                    entry.severity >= 4 -> BadgeTone.Bad
                    entry.severity == 3 -> BadgeTone.Accent
                    else -> BadgeTone.Neutral
                },
            )
            Text(formatDateTime(entry.timestampUtc), color = c.muted, style = MaterialTheme.typography.labelSmall)
        }
        Text(entry.text, fontFamily = FontFamily.Monospace, style = MaterialTheme.typography.bodySmall)
    }
}

// Shared list chrome

/** Search field, sort menu and direction, then the rows with "Show more". */
@Composable
private fun <T> AdminList(
    list: PagedListViewModel<T>,
    @StringRes searchHint: Int,
    extraFilter: @Composable () -> Unit = {},
    row: @Composable (T) -> Unit,
) {
    val c = Sizzle.colors
    LazyColumn(Modifier.fillMaxSize(), contentPadding = PaddingValues(bottom = 24.dp)) {
        item {
            Column(Modifier.padding(horizontal = 16.dp, vertical = 10.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                OutlinedTextField(
                    value = list.search,
                    onValueChange = list::updateSearch,
                    placeholder = { Text(stringResource(searchHint)) },
                    leadingIcon = { Icon(Icons.Outlined.Search, null, tint = c.muted) },
                    singleLine = true,
                    shape = FieldShape,
                    colors = sizzleFieldColors(),
                    modifier = Modifier.fillMaxWidth(),
                )
                Row(verticalAlignment = Alignment.CenterVertically) {
                    val current = list.sortOptions.firstOrNull { it.value == list.sortBy }
                    ChoiceButton(
                        current = stringResource(R.string.admin_sort_by, current?.let { stringResource(it.label) } ?: list.sortBy),
                        options = list.sortOptions.map { it.value to stringResource(it.label) },
                        onPick = { it?.let(list::sort) },
                    )
                    IconButton(onClick = list::toggleDirection) {
                        Icon(
                            if (list.sortDirection == "Asc") Icons.Filled.ArrowUpward else Icons.Filled.ArrowDownward,
                            stringResource(if (list.sortDirection == "Asc") R.string.admin_ascending else R.string.admin_descending),
                            tint = c.accentText,
                        )
                    }
                    extraFilter()
                    Box(Modifier.weight(1f))
                    list.total?.let {
                        Text(stringResource(R.string.admin_total, it), color = c.muted, style = MaterialTheme.typography.bodySmall)
                    }
                }
            }
        }
        rows(list, row)
    }
}

private fun <T> LazyListScope.rows(list: PagedListViewModel<T>, row: @Composable (T) -> Unit) {
    val failure = list.failure
    val total = list.total
    when {
        failure != null && list.items.isEmpty() -> item { ErrorView(failure, list::reload) }
        total == null -> item { Loader() }
        list.items.isEmpty() -> item { StatusView(stringResource(R.string.admin_nothing_found), kind = StatusKind.Empty) }
        else -> {
            itemsIndexed(list.items) { index, item ->
                if (index > 0) HorizontalDivider(color = Sizzle.colors.border)
                row(item)
            }
            if (list.items.size < total) {
                item {
                    Box(Modifier.fillMaxWidth().padding(12.dp), contentAlignment = Alignment.Center) {
                        SecondaryButton(stringResource(R.string.support_more), list::loadMore, enabled = !list.loading)
                    }
                }
            }
            if (failure != null) {
                item { AlertBox(failure.message(), Modifier.padding(16.dp)) }
            }
        }
    }
}

/** Text button that opens a menu of choices. */
@Composable
private fun ChoiceButton(current: String, options: List<Pair<String?, String>>, onPick: (String?) -> Unit) {
    var open by rememberSaveable { mutableStateOf(false) }
    Box {
        TextButton(onClick = { open = true }) { Text(current, color = Sizzle.colors.accentText) }
        DropdownMenu(expanded = open, onDismissRequest = { open = false }, containerColor = Sizzle.colors.surface) {
            options.forEach { (value, label) ->
                DropdownMenuItem(text = { Text(label) }, onClick = { open = false; onPick(value) })
            }
        }
    }
}
