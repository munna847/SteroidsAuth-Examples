cmake_minimum_required(VERSION 3.16)
project(SteroidsAuthCppExample LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

add_executable(SteroidsAuthCpp SteroidAuthCpp/main.cpp)
target_include_directories(SteroidsAuthCpp PRIVATE SteroidAuthCpp)

if(WIN32)
    target_link_libraries(SteroidsAuthCpp PRIVATE winhttp advapi32)
endif()
