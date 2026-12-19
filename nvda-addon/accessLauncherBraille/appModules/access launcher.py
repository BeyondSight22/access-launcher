# Access Launcher Braille Input: PC keyboard braille for testing
# Access Launcher's Braille Display Mode.
# NVDA+Shift+B toggles. F D S / J K L are dots 1-6,
# A and semicolon are dots 7 and 8. Press a cell's dots
# together and release to type it.
import ctypes

import appModuleHandler
import keyboardHandler
import scriptHandler
import ui
import wx

DOT_KEYS = {
    "f": 1, "d": 2, "s": 3,
    "j": 4, "k": 5, "l": 6,
    "a": 7, ";": 8,
}
VK = {"f": 0x46, "d": 0x44, "s": 0x53, "j": 0x4A, "k": 0x4B,
      "l": 0x4C, "a": 0x41, ";": 0xBA}

# English grade 1, dots as a frozenset string like "1245".
CELLS = {
    "1": "a", "12": "b", "14": "c", "145": "d", "15": "e",
    "124": "f", "1245": "g", "125": "h", "24": "i", "245": "j",
    "13": "k", "123": "l", "134": "m", "1345": "n", "135": "o",
    "1234": "p", "12345": "q", "1235": "r", "234": "s", "2345": "t",
    "136": "u", "1236": "v", "2456": "w", "1346": "x",
    "13456": "y", "1356": "z",
    "2": ",", "23": ";", "25": ":", "256": ".", "236": "?",
    "235": "!", "35": "-", "36": "-", "34": "/",
    "5": "'", "45": '"', "6": "CAPITAL", "3456": "NUMBER",
    "46": "(", "456": ")", "16": "*", "126": "<",
    "345": ">", "123456": "for", "12346": "and",
    "12356": "the", "2346": "with", "23456": "ing",
    "16": "ch", "146": "sh", "1456": "th", "156": "wh",
    "1246": "ed", "12456": "er", "1256": "ou", "246": "ow",
    "26": "ea", "346": "ar", "1356": "z",
}
DIGITS = {"a": "1", "b": "2", "c": "3", "d": "4", "e": "5",
          "f": "6", "g": "7", "h": "8", "i": "9", "j": "0"}
KEY_NAMES = {".": "period", ",": "comma", ";": "semicolon",
             ":": "colon", "?": "question", "!": "exclamation",
             "-": "hyphen", "/": "slash", "'": "apostrophe",
             '"': "quote", "(": "leftParen", ")": "rightParen",
             "*": "asterisk", "<": "lessThan", ">": "greaterThan"}


def _key_down(vk):
    return bool(ctypes.windll.user32.GetAsyncKeyState(vk) & 0x8000)


class AppModule(appModuleHandler.AppModule):
    scriptCategory = "Access Launcher Braille"

    def __init__(self):
        super().__init__()
        self.enabled = False
        self._dots = set()
        self._polling = False
        self._capital = False
        self._number = False

    @scriptHandler.script(
        description="Toggle Access Launcher braille input",
        gesture="kb:NVDA+shift+b")
    def script_toggle(self, gesture):
        self.enabled = not self.enabled
        self._dots.clear()
        self._capital = False
        self._number = False
        ui.message("Braille input on." if self.enabled else "Braille input off.")

    def _dot_script(self, key):
        if not self.enabled:
            keyboardHandler.KeyboardInputGesture.fromName(key).send()
            return
        self._dots.add(DOT_KEYS[key])
        if not self._polling:
            self._polling = True
            wx.CallLater(30, self._poll)

    def _poll(self):
        # Keep collecting while any dot key is held; emit the
        # cell once every dot key is released.
        held = [k for k, vk in VK.items() if _key_down(vk)]
        for k in held:
            self._dots.add(DOT_KEYS[k])
        if held:
            wx.CallLater(30, self._poll)
            return
        self._polling = False
        dots = "".join(str(d) for d in sorted(self._dots))
        self._dots.clear()
        if dots:
            self._emit(dots)

    def _emit(self, dots):
        if dots == "7":
            keyboardHandler.KeyboardInputGesture.fromName("backspace").send()
            return
        if dots == "8":
            keyboardHandler.KeyboardInputGesture.fromName("enter").send()
            return
        text = CELLS.get(dots)
        if text is None:
            ui.message("Dots " + " ".join(dots))
            return
        if text == "CAPITAL":
            self._capital = True
            return
        if text == "NUMBER":
            self._number = True
            return
        if self._number and text in DIGITS:
            text = DIGITS[text]
        elif self._capital:
            text = text[:1].upper() + text[1:]
            self._capital = False
        if len(text) == 1 and not text.isalnum():
            keyboardHandler.KeyboardInputGesture.fromName(
                KEY_NAMES.get(text, text)).send()
        else:
            for ch in text:
                keyboardHandler.KeyboardInputGesture.fromName(ch).send()

    @scriptHandler.script(gesture="kb:f")
    def script_dot_f(self, gesture):
        self._dot_script("f")

    @scriptHandler.script(gesture="kb:d")
    def script_dot_d(self, gesture):
        self._dot_script("d")

    @scriptHandler.script(gesture="kb:s")
    def script_dot_s(self, gesture):
        self._dot_script("s")

    @scriptHandler.script(gesture="kb:j")
    def script_dot_j(self, gesture):
        self._dot_script("j")

    @scriptHandler.script(gesture="kb:k")
    def script_dot_k(self, gesture):
        self._dot_script("k")

    @scriptHandler.script(gesture="kb:l")
    def script_dot_l(self, gesture):
        self._dot_script("l")

    @scriptHandler.script(gesture="kb:a")
    def script_dot_a(self, gesture):
        self._dot_script("a")

    @scriptHandler.script(gesture="kb:;")
    def script_dot_semicolon(self, gesture):
        self._dot_script(";")
