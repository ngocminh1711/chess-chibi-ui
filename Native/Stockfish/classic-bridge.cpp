// GPL-3.0-or-later. Embedded Stockfish 11 classical evaluation.
#include "bitboard.h"
#include "endgame.h"
#include "position.h"
#include "search.h"
#include "thread.h"
#include "uci.h"
#include <algorithm>
#include <cstring>
#include <mutex>
#include <ostream>
#include <sstream>

namespace PSQT { void init(); }
static std::mutex gate;
static bool initialized = false;

namespace {
struct NullBuffer : std::streambuf {
    int overflow(int c) override { return traits_type::not_eof(c); }
};
}
std::ostream& chibi_silent_output() {
    static NullBuffer buffer;
    static std::ostream stream(&buffer);
    return stream;
}

extern "C" __attribute__((visibility("default")))
int chibi_stockfish_move(const char* history, int skill, int milliseconds, char* output, int capacity) {
    if (!history || !output || capacity < 6) return 0;
    std::lock_guard<std::mutex> lock(gate);
    try {
        if (!initialized) {
            UCI::init(Options);
            PSQT::init();
            Bitboards::init();
            Position::init();
            Bitbases::init();
            Endgames::init();
            Threads.set(1);
            Options["Hash"] = std::string("8");
            Search::clear();
            initialized = true;
        }
        Options["Skill Level"] = std::to_string(std::max(0, std::min(skill, 20)));
        StateListPtr states(new std::deque<StateInfo>(1));
        Position pos;
        pos.set("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
                false, &states->back(), Threads.main());
        std::istringstream input(history);
        for (std::string token; input >> token;) {
            Move move = UCI::to_move(pos, token);
            if (move == MOVE_NONE) return 0;
            states->emplace_back();
            pos.do_move(move, states->back());
        }
        Search::LimitsType limits;
        limits.startTime = now();
        limits.movetime = std::max(50, std::min(milliseconds, 5000));
        Threads.start_thinking(pos, states, limits);
        Threads.main()->wait_for_search_finished();
        if (Threads.main()->rootMoves.empty()) return 0;
        std::string best = UCI::move(Threads.main()->rootMoves[0].pv[0], false);
        if (best.size() < 4 || best.size() >= static_cast<size_t>(capacity)) return 0;
        std::memcpy(output, best.c_str(), best.size() + 1);
        return 1;
    } catch (...) { return 0; }
}
