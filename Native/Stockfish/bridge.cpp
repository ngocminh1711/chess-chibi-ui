// GPL-3.0-or-later. Native bridge to Stockfish 17.1.
#include "bitboard.h"
#include "engine.h"
#include "misc.h"
#include "position.h"
#include <algorithm>
#include <cstring>
#include <memory>
#include <mutex>
#include <sstream>

static std::mutex gate;
static std::unique_ptr<Stockfish::Engine> engine;
static std::string best;

extern "C" __attribute__((visibility("default")))
int chibi_stockfish_move(const char* history, int skill, int milliseconds, char* output, int capacity) {
    if (!history || !output || capacity < 6) return 0;
    std::lock_guard<std::mutex> lock(gate);
    try {
        if (!engine) {
            Stockfish::Bitboards::init();
            Stockfish::Position::init();
            engine = std::make_unique<Stockfish::Engine>();
            engine->set_on_verify_networks([](auto) {});
            engine->set_on_update_full([](const auto&) {});
            engine->set_on_update_no_moves([](const auto&) {});
            engine->set_on_iter([](const auto&) {});
            engine->set_on_bestmove([](auto move, auto) { best = std::string(move); });
        }
        std::istringstream option("name Skill Level value " + std::to_string(std::clamp(skill, 0, 20)));
        engine->get_options().setoption(option);
        std::istringstream input(history);
        std::vector<std::string> moves;
        for (std::string move; input >> move;) moves.push_back(move);
        engine->set_position("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", moves);
        best.clear();
        Stockfish::Search::LimitsType limits;
        limits.startTime = Stockfish::now();
        limits.movetime = std::clamp(milliseconds, 50, 5000);
        engine->go(limits);
        engine->wait_for_search_finished();
        if (best.size() < 4 || best.size() >= static_cast<size_t>(capacity)) return 0;
        std::memcpy(output, best.c_str(), best.size() + 1);
        return 1;
    } catch (...) { return 0; }
}
